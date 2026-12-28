using tezcat.Framework.ArchetypeECS;

namespace tezcat.Framework.Core
{
    public abstract class TezEntityProtoObjectData : TezProtoObjectData
    {
        /// <summary>
        /// 创建Entity
        /// </summary>
        public TezWorld.Entity instantiateEntity()
        {
            var entity = TezWorld.instance.createEntity();
            this.onCreateEntity(ref entity);
            this.onInit();
            return entity;
        }

        protected abstract void onCreateEntity(ref TezWorld.Entity entity);
    }
}