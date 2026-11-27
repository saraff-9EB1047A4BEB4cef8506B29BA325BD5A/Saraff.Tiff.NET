using System.Collections.Generic;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

internal sealed class TestTag:ITagValues {

    private readonly object[] _values;

    internal TestTag(TiffTags tagId,TiffDataType dataType,Type itemType,params object[] values) {
        this.TagId=tagId;
        this.DataType=dataType;
        this.ItemType=itemType;
        this._values=values;
    }

    public TiffTags TagId { get; }

    public TiffDataType DataType { get; }

    public Type ItemType { get; }

    public int Count => this._values.Length;

    public object GetValue(int index) {
        return this._values[index];
    }

    public IEnumerable<object> GetValues() {
        return this._values;
    }
}

internal sealed class TagOnly:ITag {

    internal TagOnly(TiffTags tagId) {
        this.TagId=tagId;
    }

    public TiffTags TagId { get; }
}

internal static class TiffTestHelper {

    internal static List<(TiffTags Tag, ITag TagObject, List<object?> Values)> ReadDirectory(TiffReader reader) {
        var result=new List<(TiffTags Tag,ITag TagObject,List<object?> Values)>();
        ITag? tag;
        while((tag=reader.ReadTag())!=null) {
            var values=new List<object?>();
            object? value;
            while((value=reader.ReadValue())!=null) {
                values.Add(value);
            }
            result.Add((tag.TagId,tag,values));
        }
        return result;
    }
}
