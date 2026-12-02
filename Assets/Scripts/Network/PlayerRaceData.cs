using Unity.Collections;
using Unity.Netcode;

namespace Network
{
    public struct PlayerRaceData : INetworkSerializable, System.IEquatable<PlayerRaceData>
    {
        public ulong PlayerId;
        public FixedString32Bytes PlayerName;
        public int Score;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer)
            where T : IReaderWriter
        {
            serializer.SerializeValue(ref PlayerId);
            serializer.SerializeValue(ref PlayerName);
            serializer.SerializeValue(ref Score);
        }

        public bool Equals(PlayerRaceData other)
        {
            return PlayerId == other.PlayerId &&
                   PlayerName == other.PlayerName &&
                   Score == other.Score;
        }
    }
}