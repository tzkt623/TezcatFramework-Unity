

namespace tezcat.Framework.Core
{
//     public interface ITezProtoLoader
//     {
//         void loadProtoData(TezSaveController.Reader reader);
//     }

    public interface ITezSaver
    {
        void serialize(TezSaveController.Writer writer);
    }

    public interface ITezLoader
    {
        void deserialize(TezSaveController.Reader reader);
    }

    public interface ITezSerializable : ITezSaver, ITezLoader
    {

    }

    //     public interface ITezSaver
    //     {
    //         void setOwner(ITezSerializable owner);
    //         void serialize(TezSaveController.Writer writer);
    //     }
    // 
    //     public interface ITezLoader
    //     {
    //         void setOwner(ITezSerializable owner);
    //         void deserialize(TezSaveController.Reader reader);
    //     }

    /*
    public interface ITezSerializable
    {
        ITezSaver getSaver();
        ITezLoader getLoader();
    }

    public interface ITezSerializable<Saver, Loader, Master> : ITezSerializable
        where Saver : ITezSaver<Master>, new()
        where Loader : ITezLoader<Master>, new()
        where Master : ITezSerializable
    {
        ITezSaver ITezSerializable.getSaver()
        {
            return this.createSaver();
        }

        ITezLoader ITezSerializable.getLoader()
        {
            return this.createLoader();
        }

        Saver createSaver() 
        {
            var s = new Saver();
            s.setOwner((Master)this);
            return s;
        }

        Loader createLoader() 
        {
            var l = new Loader();
            l.setOwner((Master)this);
            return l;
        }
    }

    public interface ITezSaver
    {
        void serialize(TezSaveController.Writer writer);
    }

    public interface ITezSaver<T>
        : ITezSaver
        where T : ITezSerializable
    {
        void setOwner(T master);
    }

    public interface ITezLoader
    {
        void deserialize(TezSaveController.Reader reader);
    }

    public interface ITezLoader<T>
        : ITezLoader
    where T : ITezSerializable
    {
        void setOwner(T master);
    }
    */
}