using System.IO;
using Yukar.Common.Rom;

namespace Bakin.Bank_System
{
    public class ItemEquipmentChunk : IChunk
    {
        public string GuidString { get; set; }
        public string Name { get; set; }
        public int Quantity { get; set; }
        public decimal WeightPerUnit { get; set; }
        public string HashId { get; set; } = string.Empty;

        public void load(BinaryReader reader)
        {
            GuidString = reader.ReadString();
            Name = reader.ReadString();
            Quantity = reader.ReadInt32();
            WeightPerUnit = reader.ReadDecimal();
            HashId = reader.ReadString();
        }

        public void save(BinaryWriter writer)
        {
            writer.Write(GuidString);
            writer.Write(Name);
            writer.Write(Quantity);
            writer.Write(WeightPerUnit);
            writer.Write(HashId);
        }
    }
}