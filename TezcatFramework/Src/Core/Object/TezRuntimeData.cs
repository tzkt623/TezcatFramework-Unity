namespace tezcat.Framework.Core
{
    /// <summary>
    /// 运行时数据
    /// 
    /// 原型数据只是保存模版数据
    /// 比如一个单位,他有生命值,攻击力,防御力,伤害
    /// 那原型对象是保存最大生命值,攻击力,防御力,伤害
    /// </summary>
//     public class TezRuntimeData : ITezCloseable, ITezSerializable
//     {
//         TezProtoObjectData mProtoData = null;
//         public TezProtoObjectData protoObjectData
//         {
//             get { return mProtoData; }
//         }
// 
//         public void init(TezProtoObjectData protoData)
//         {
//             mProtoData = protoData;
//             mProtoData.retain();
//         }
// 
//         public void close()
//         {
//             mProtoData.close();
//         }
// 
//         public void serialize(TezSaveController.Writer writer)
//         {
//             mProtoData.protoInfo.serialize(writer);
//         }
// 
//         public void deserialize(TezSaveController.Reader reader)
//         {
//             throw new NotImplementedException();
//         }
//     }
}