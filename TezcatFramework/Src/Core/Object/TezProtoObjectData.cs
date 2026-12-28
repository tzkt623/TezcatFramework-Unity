using tezcat.Framework.Utility;

namespace tezcat.Framework.Core
{
    /// <summary>
    /// 元数据信息里面必须包含整个对象的所有数据
    /// 
    /// 数据有三种使用方法
    /// 1.被N个单位共享,改变此数据会改变所有单位的数据
    /// 2.被N个单位复制,改变此数据不会改变其他单位的数据
    /// 3.被变成运行时数据,创造出一个新的原型,此数据会被运行时数据库管理
    /// 
    /// 当从数据库里面生成一个对象时,需要明确知道此对象是不是可以共享的对象
    /// 1.如果是可共享对象,那么全部共享数据库的数据,新对象的数据全都是同一个
    /// 2.如果是不可共享对象,那么复制一份数据,新对象的数据是独立的
    /// 
    /// </summary>
    /// 

    public enum TezProtoObjectCreateMode
    {
        /// <summary>
        /// 共享数据
        /// 
        /// 如果是共享不可变对象,共享自己的数据
        /// 如果是共享可变对象,共享自己的数据
        /// 如果是独占可变对象,新建运行时数据
        /// </summary>
        Share,

        /// <summary>
        /// 新建数据
        /// 
        /// 如果是共享不可变对象,共享自己的数据
        /// 如果是共享可变对象,新建运行时的数据
        /// 如果是独占可变对象,新建运行时数据
        /// </summary>
        New
    }

    public interface ITezProtoData
    {

    }

    public abstract class TezProtoObjectData
        : ITezCloseable
        , ITezSerializable
    {
        public interface ICreateFactory
        {
            TezProtoObjectData newObject();
            TezProtoObjectData shareObject();
        }

        /// <summary>
        /// 独占可变
        /// 允许修改,不允许共享
        /// </summary>
        struct UniqueMutableCreator : ICreateFactory
        {
            TezProtoObjectData mData;

            public UniqueMutableCreator(TezProtoObjectData data)
            {
                mData = data;
            }

            public TezProtoObjectData shareObject()
            {
                return mData.newProtoDataFromThis();
            }

            public TezProtoObjectData newObject()
            {
                return mData.newProtoDataFromThis();
            }
        }

        /// <summary>
        /// 共享可变数据
        /// 允许修改,允许共享
        /// </summary>
        struct SharedMutableCreator : ICreateFactory
        {
            TezProtoObjectData mData;

            public SharedMutableCreator(TezProtoObjectData data)
            {
                mData = data;
            }

            TezProtoObjectData ICreateFactory.shareObject()
            {
                return mData.shareProtoDataFromThis();
            }

            TezProtoObjectData ICreateFactory.newObject()
            {
                return mData.newProtoDataFromThis();
            }
        }

        /// <summary>
        /// 共享不可变数据
        /// 无法修改,只允许共享
        /// </summary>
        struct SharedImmutableCreator : ICreateFactory
        {
            TezProtoObjectData mData;

            public SharedImmutableCreator(TezProtoObjectData data)
            {
                mData = data;
            }

            TezProtoObjectData ICreateFactory.shareObject()
            {
                return mData;
            }

            TezProtoObjectData ICreateFactory.newObject()
            {
                throw new NotImplementedException("SharedImmutable Object Can not new Object");
            }
        }

        protected TezProtoInfoWrapper mProtoInfo = TezObjectPool.create<TezProtoInfoWrapper>();
        public TezProtoInfoWrapper protoInfo => mProtoInfo;


        private ICreateFactory mCreateFactory = null;
        /// <summary>
        /// 工厂
        /// </summary>
        public ICreateFactory createFactory
        {
            get
            {
                if (mCreateFactory == null)
                {
                    switch (mProtoInfo.sharedType)
                    {
                        case TezProtoDataSharedType.SharedImmutable:
                            mCreateFactory = new SharedImmutableCreator(this);
                            break;
                        case TezProtoDataSharedType.SharedMutable:
                            mCreateFactory = new SharedMutableCreator(this);
                            break;
                        case TezProtoDataSharedType.UniqueMutable:
                            mCreateFactory = new UniqueMutableCreator(this);
                            break;
                        default:
                            throw new InvalidOperationException("mCreateFactory");
                    }

                }

                return mCreateFactory;
            }
        }


        public void close()
        {
            this.onClose();
        }

        protected abstract void onInit();

        public void retain()
        {
            mProtoInfo.retain();
        }

        //         public TezProtoObjectData createDataWhitMe()
        //         {
        //             return mCreateFactory.createDataByMe();
        //         }
        // 
        //         public TezProtoObjectData copyDataWhitMe()
        //         {
        //             return this.copyOrShareFromThis();
        //         }

        public TezProtoObjectData createDataWhitMe(TezProtoObjectCreateMode mode)
        {
            switch (mode)
            {
                case TezProtoObjectCreateMode.Share:
                    return this.createFactory.shareObject();
                case TezProtoObjectCreateMode.New:
                    return this.createFactory.newObject();
                default:
                    break;
            }

            throw new System.Exception();
        }

        public T createDataWhitMe<T>(TezProtoObjectCreateMode mode) where T : TezProtoObjectData
        {
            switch (mode)
            {
                case TezProtoObjectCreateMode.Share:
                    return (T)this.createFactory.shareObject();
                case TezProtoObjectCreateMode.New:
                    return (T)this.createFactory.newObject();
                default:
                    break;
            }

            throw new System.Exception();
        }

        /// <summary>
        /// <para>如果是共享对象 会共享自身</para>
        /// <para>不是共享对象 会复制自身</para>
        /// <para>复制之后的对象与原型对象不是同一个,但是他们的ItemID相同</para>
        /// </summary>
        //         private TezProtoObjectData copyOrShareFromThis()
        //         {
        //             //如果是共享类型,那么直接将当前数据注入到新对象中
        //             if (mProtoInfo.isSharedType)
        //             {
        //                 return this;
        //             }
        // 
        //             //如果不是共享类型,那么需要先复制一份数据
        //             //然后再将数据注入到新对象中
        //             var data = this.beginNewObject_JustNewProtoData();
        //             //copy一份数据不会修改info的元数据
        //             data.mProtoInfo.sharedProtoInfoFrom(mProtoInfo);
        //             data.endNewObject_CopyDataFrom(this);
        //             return data;
        //         }

        private TezProtoObjectData shareProtoDataFromThis()
        {
            return this;
        }

        /// <summary>
        /// 新建一个数据对象,复制原型的数据,但与当前原型对象不是同一个,并且ItemID也不同
        /// </summary>
        private TezProtoObjectData newProtoDataFromThis()
        {
            var data = this.beginNewObject_JustNewProtoData();
            //copy一份数据不会修改info的元数据
            //只会修改引用计数
            data.mProtoInfo.sharedProtoInfoFrom(mProtoInfo);
            //重新生成protoinfo
            data.mProtoInfo.redefineProtoInfo();
            data.endNewObject_CopyDataFrom(this);
            return data;
        }

        protected abstract TezProtoObjectData beginNewObject_JustNewProtoData();
        protected abstract void endNewObject_CopyDataFrom(TezProtoObjectData other);

        //把存档数据加载到类中
        void ITezLoader.deserialize(TezSaveController.Reader reader)
        {
            mProtoInfo.deserialize(reader);

            reader.enterObject(TezBuildInName.SaveChunkName.ObjectData);
            this.onDeserialize(reader);
            reader.exitObject(TezBuildInName.SaveChunkName.ObjectData);
        }

        protected abstract void onDeserialize(TezSaveController.Reader reader);

        void ITezSaver.serialize(TezSaveController.Writer writer)
        {
            mProtoInfo.serialize(writer);
        }

        protected virtual void onClose()
        {
            mCreateFactory = null;
            if (mProtoInfo.recycleToPool())
            {
                mProtoInfo = null;
            }
        }

        public bool isTheSameProtoDataOf(TezProtoObjectData other)
        {
            return this.protoInfo.itemID == other.protoInfo.itemID;
        }

        public bool isTheSameDataBaseIDOf(TezProtoObjectData other)
        {
            return this.protoInfo.itemID.DBID == other.protoInfo.itemID.DBID;
        }
    }
}