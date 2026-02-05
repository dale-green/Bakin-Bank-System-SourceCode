using System.IO;
using Yukar.Common.Rom;

namespace Bakin.Bank_System
{
    public class CurrencyChunk : IChunk
    {
        public int Money { get; set; }
        public int CustomCurrency { get; set; }
        public string HashId { get; set; } = string.Empty;

        public void load(BinaryReader reader)
        {
            Money = reader.ReadInt32();
            CustomCurrency = reader.ReadInt32();
            HashId = reader.ReadString();
        }

        public void save(BinaryWriter writer)
        {
            writer.Write(Money);
            writer.Write(CustomCurrency);
            writer.Write(HashId);
        }
    }
}