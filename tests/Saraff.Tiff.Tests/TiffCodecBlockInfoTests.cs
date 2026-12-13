using System;
using System.Collections.Generic;
using Saraff.Tiff;
using Saraff.Tiff.Core;

namespace Saraff.Tiff.Tests;

public class TiffCodecBlockInfoTests {

    [Fact]
    public void Empty_HasZeroValues() {
        var empty=TiffCodecBlockInfo.Empty;
        Assert.Equal(0,empty.RowsInStrip);
        Assert.Equal(0,empty.StripIndex);
    }

    [Fact]
    public void FullConstructor_StoresBlockInfoAndLimit() {
        var tags=new Dictionary<TiffTags,object> { [TiffTags.ImageWidth]=640 };
        var blockInfo=new TiffCodecBlockInfo(64,3);
        var context=new TiffCodecContext(TiffByteOrder.BigEndian,tags,1024,blockInfo);
        Assert.Equal(TiffByteOrder.BigEndian,context.ByteOrder);
        Assert.Equal(1024,context.MaxDecodedBytes);
        Assert.Equal(blockInfo,context.BlockInfo);
        Assert.Same(tags,context.Tags);
    }

    [Fact]
    public void ZeroLimitConstructor_StoresBlockInfo() {
        var blockInfo=new TiffCodecBlockInfo(64,0);
        var context=new TiffCodecContext(TiffByteOrder.LittleEndian,null,0,blockInfo);
        Assert.Equal(0,context.MaxDecodedBytes);
        Assert.Equal(blockInfo,context.BlockInfo);
    }

    [Fact]
    public void ExistingThreeArgumentCall_WithDefaultIsNotAmbiguous() {
        var context=new TiffCodecContext(TiffByteOrder.LittleEndian,null,default);
        Assert.Equal(0,context.MaxDecodedBytes);
        Assert.Equal(TiffCodecBlockInfo.Empty,context.BlockInfo);
    }

    [Fact]
    public void ExistingConstructors_UseEmptyBlockInfo() {
        Assert.Equal(TiffCodecBlockInfo.Empty,new TiffCodecContext().BlockInfo);
        Assert.Equal(TiffCodecBlockInfo.Empty,new TiffCodecContext(TiffByteOrder.BigEndian).BlockInfo);
        Assert.Equal(TiffCodecBlockInfo.Empty,new TiffCodecContext(TiffByteOrder.LittleEndian,null).BlockInfo);
        Assert.Equal(TiffCodecBlockInfo.Empty,new TiffCodecContext(TiffByteOrder.LittleEndian,null,100).BlockInfo);
    }

    [Fact]
    public void NegativeRowsInStrip_Throws() {
        var exception=Assert.Throws<ArgumentOutOfRangeException>(()=>new TiffCodecBlockInfo(-1,0));
        Assert.Equal("rowsInStrip",exception.ParamName);
    }

    [Fact]
    public void NegativeStripIndex_Throws() {
        var exception=Assert.Throws<ArgumentOutOfRangeException>(()=>new TiffCodecBlockInfo(0,-1));
        Assert.Equal("stripIndex",exception.ParamName);
    }

    [Fact]
    public void EqualValues_AreEqual() {
        var left=new TiffCodecBlockInfo(64,2);
        var right=new TiffCodecBlockInfo(64,2);
        Assert.Equal(left,right);
        Assert.True(left.Equals(right));
    }
}
