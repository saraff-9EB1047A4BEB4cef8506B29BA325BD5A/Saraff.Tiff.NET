using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;

namespace Saraff.Tiff.Core {

    internal sealed class _TiffWriterCore:TiffWriter {

        private readonly TiffWriterOptions _options;
        private readonly TiffBinaryWriter _writer;

        internal _TiffWriterCore(Stream stream,TiffWriterOptions options):base(stream,options.LeaveOpen,options.Codecs,options.ValueCodecs) {
            this._options=options;
            this.ByteOrder=options.ByteOrder;
            this._writer=new TiffBinaryWriter(stream,options.ByteOrder,options.BaseOffset);
        }

        public override void Flush() {
            this._writer.Flush();
        }

        public override TiffHandle WriteHeader() {
            this.ThrowIfDisposed();
            var position=this._writer.Position;
            if(position!=0) {
                throw new InvalidOperationException("The TIFF header must be written at position 0.");
            }
            if(position>uint.MaxValue) {
                throw new NotSupportedException("Classic TIFF cannot address data beyond 4 GiB.");
            }

            this._writer.WriteUInt16((ushort)(this._options.ByteOrder==TiffByteOrder.BigEndian?0x4d4d:0x4949));
            this._writer.WriteUInt16(42);
            var handle=TiffHandle.Create(this._writer.Position);
            this._writer.WriteUInt32(0);
            return handle;
        }

        public override TiffHandle WriteImageFileDirectory(TiffHandle owner,Collection<ITag> tags) {
            this.ThrowIfDisposed();
            if(owner==null) {
                throw new ArgumentNullException(nameof(owner));
            }
            if(tags==null) {
                throw new ArgumentNullException(nameof(tags));
            }
            if(!owner.IsOpen) {
                throw new ArgumentException("The owner handle is closed.",nameof(owner));
            }
            if(tags.Count>ushort.MaxValue) {
                throw new ArgumentException("A TIFF directory cannot contain more than 65535 tags.",nameof(tags));
            }

            var values=new List<ITagValues>(tags.Count);
            var seenTags=new HashSet<ushort>();
            foreach(var tag in tags) {
                if(tag==null) {
                    throw new ArgumentException("The tag collection cannot contain null entries.",nameof(tags));
                }
                if(tag is not ITagValues tagValues) {
                    throw new ArgumentException("The tag must implement ITagValues.",nameof(tags));
                }
                if(!seenTags.Add((ushort)tagValues.TagId)) {
                    throw new ArgumentException($"Duplicate TIFF tag 0x{(ushort)tagValues.TagId:X4}.",nameof(tags));
                }
                values.Add(tagValues);
            }
            values.Sort((left,right)=>((ushort)left.TagId).CompareTo((ushort)right.TagId));

            var serialized=new List<SerializedTag>(values.Count);
            foreach(var tag in values) {
                var itemSize=tag.DataType==TiffDataType.TIFF_ASCII?1:TiffTypeTable.Sizeof(tag.DataType,this.ValueCodecs);
                if(itemSize<=0) {
                    throw new ArgumentException($"The tag 0x{(ushort)tag.TagId:X4} has an invalid data type.",nameof(tags));
                }
                if(tag.Count<=0) {
                    throw new ArgumentException($"The tag 0x{(ushort)tag.TagId:X4} has no values.",nameof(tags));
                }
                var estimatedSize=(long)itemSize*tag.Count;
                if(estimatedSize>this._options.MaxValueBytes) {
                    throw new ArgumentException($"The value of tag 0x{(ushort)tag.TagId:X4} exceeds the configured maximum tag value size.",nameof(tags));
                }
                var data=this.SerializeTag(tag);
                if(data.Length>this._options.MaxValueBytes) {
                    throw new ArgumentException($"The value of tag 0x{(ushort)tag.TagId:X4} exceeds the configured maximum tag value size.",nameof(tags));
                }
                if(itemSize<=0||data.Length%itemSize!=0) {
                    throw new ArgumentException($"The tag 0x{(ushort)tag.TagId:X4} has an invalid data type or value length.",nameof(tags));
                }
                var count=data.Length/itemSize;
                if(count<=0) {
                    throw new ArgumentException($"The tag 0x{(ushort)tag.TagId:X4} has no values.",nameof(tags));
                }
                if(count!=tag.Count) {
                    throw new ArgumentException($"The value count of tag 0x{(ushort)tag.TagId:X4} does not match its serialized data.",nameof(tags));
                }
                serialized.Add(new SerializedTag(tag,data,count));
            }

            var ifdOffset=this._writer.Position;
            if(ifdOffset>uint.MaxValue) {
                throw new NotSupportedException("Classic TIFF cannot address data beyond 4 GiB.");
            }
            owner.WriteOffset(this._writer,(uint)ifdOffset);

            this._writer.WriteUInt16((ushort)serialized.Count);

            var delayed=new List<DelayedValue>();
            foreach(var tag in serialized) {
                this._writer.WriteUInt16((ushort)tag.Tag.TagId);
                this._writer.WriteUInt16((ushort)tag.Tag.DataType);
                this._writer.WriteUInt32((uint)tag.Count);

                if(tag.Data.Length>4) {
                    var handle=TiffHandle.Create(this._writer.Position);
                    this._writer.WriteUInt32(0);
                    delayed.Add(new DelayedValue(handle,tag.Data));
                } else {
                    this._writer.WriteBytes(tag.Data);
                    for(var i=tag.Data.Length; i<4; i++) {
                        this._writer.WriteByte(0);
                    }
                }
            }

            var ifdHandle=TiffHandle.Create(this._writer.Position);
            this._writer.WriteUInt32(0);

            foreach(var item in delayed) {
                if((this._writer.Position&1)!=0) {
                    this._writer.WriteByte(0);
                }
                if(this._writer.Position>uint.MaxValue) {
                    throw new NotSupportedException("Classic TIFF cannot address data beyond 4 GiB.");
                }
                item.Handle.WriteOffset(this._writer,(uint)this._writer.Position);
                this._writer.WriteBytes(item.Data);
            }

            return ifdHandle;
        }

        public override TiffHandle WriteData(byte[] data) {
            this.ThrowIfDisposed();
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }
            var offset=this._writer.Position;
            if(offset>uint.MaxValue) {
                throw new NotSupportedException("Classic TIFF cannot address data beyond 4 GiB.");
            }
            var handle=TiffHandle.Create(offset);
            this._writer.WriteBytes(data);
            return handle;
        }

        private byte[] SerializeTag(ITagValues tag) {
            using(var stream=new MemoryStream()) {
                var writer=new TiffBinaryWriter(stream,this._options.ByteOrder);
                if(tag.DataType==TiffDataType.TIFF_ASCII) {
                    foreach(var value in tag.GetValues()) {
                        if(value is string text) {
                            foreach(var character in text) {
                                writer.WriteByte((byte)character);
                            }
                            writer.WriteByte(0);
                        } else if(value is char character) {
                            writer.WriteByte((byte)character);
                        } else if(value is byte byteValue) {
                            writer.WriteByte(byteValue);
                        } else {
                            throw new ArgumentException($"The tag 0x{(ushort)tag.TagId:X4} contains an unsupported ASCII value.",nameof(tag));
                        }
                    }
                } else {
                    foreach(var value in tag.GetValues()) {
                        TiffValueCodec.Write(writer,tag.DataType,value,this.ValueCodecs);
                    }
                }
                return stream.ToArray();
            }
        }

        private sealed class SerializedTag {

            internal SerializedTag(ITagValues tag,byte[] data,int count) {
                this.Tag=tag;
                this.Data=data;
                this.Count=count;
            }

            internal ITagValues Tag { get; }

            internal byte[] Data { get; }

            internal int Count { get; }
        }

        private sealed class DelayedValue {

            internal DelayedValue(TiffHandle handle,byte[] data) {
                this.Handle=handle;
                this.Data=data;
            }

            internal TiffHandle Handle { get; }

            internal byte[] Data { get; }
        }
    }
}
