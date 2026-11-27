namespace Saraff.Tiff.Automaton.Reader {

    internal interface IReaderAutomaton {

        void ReadHeader();

        int ReadImageFileDirectory();

        ITag? ReadTag();

        object? ReadValue();

        byte[] ReadData(TiffHandle handle,long count);
    }
}
