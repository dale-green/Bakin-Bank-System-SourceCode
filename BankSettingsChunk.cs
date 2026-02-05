using System;
using System.Collections.Generic;
using System.IO;
using Yukar.Common.Rom;

namespace Bakin.Bank_System
{
    public class BankSettingsChunk : IChunk
    {
        public static readonly Guid ChunkId = new Guid("5a34116b-1abb-4728-9fe8-6528c35a0418");

        private bool StoringItems { get; set; }
        private bool StoringEquipment { get; set; }
        private bool StoringMoney { get; set; }
        private bool StoringCustomCurrency { get; set; }

        private bool CustomCurrencyExplicitSetup { get; set; }
        public string CustomCurrencyVarName { get; private set; } = string.Empty;
        private string CustomCurrencyName { get; set; } = string.Empty;
        private string CustomCurrencyAbbreviation { get; set; } = string.Empty;

        public bool IsRestrictingItemQuantity { get; private set; }
        public string RestrictItemVarName { get; private set; } = string.Empty;
        public int RestrictItemQuantity { get; private set; } = 1;

        public bool IsRestrictingEquipmentQuantity { get; private set; }
        public string RestrictEquipmentVarName { get; private set; } = string.Empty;
        public int RestrictEquipmentQuantity { get; private set; } = 1;

        public bool IsRestrictingWeightCapacity { get; private set; }
        public string RestrictWeightVarName { get; private set; } = string.Empty;
        public int RestrictWeightCapacity { get; private set; } = 1;

        public bool IsOverridingMoneyLabel { get; private set; }
        public string MoneyLabel { get; private set; } = string.Empty;

        public void load(BinaryReader reader)
        {
            StoringItems = reader.ReadBoolean();
            StoringEquipment = reader.ReadBoolean();
            StoringMoney = reader.ReadBoolean();
            StoringCustomCurrency = reader.ReadBoolean();
            CustomCurrencyExplicitSetup = reader.ReadBoolean();
            CustomCurrencyVarName = reader.ReadString();
            CustomCurrencyName = reader.ReadString();
            CustomCurrencyAbbreviation = reader.ReadString();
            IsRestrictingItemQuantity = reader.ReadBoolean();
            RestrictItemVarName = reader.ReadString();
            RestrictItemQuantity = reader.ReadInt32();
            IsRestrictingEquipmentQuantity = reader.ReadBoolean();
            RestrictEquipmentVarName = reader.ReadString();
            RestrictEquipmentQuantity = reader.ReadInt32();
            IsRestrictingWeightCapacity = reader.ReadBoolean();
            RestrictWeightVarName = reader.ReadString();
            RestrictWeightCapacity = reader.ReadInt32();
            IsOverridingMoneyLabel = reader.ReadBoolean();
            MoneyLabel = reader.ReadString();
        }

        public void save(BinaryWriter writer)
        {
            writer.Write(StoringItems);
            writer.Write(StoringEquipment);
            writer.Write(StoringMoney);
            writer.Write(StoringCustomCurrency);
            writer.Write(CustomCurrencyExplicitSetup);
            writer.Write(CustomCurrencyVarName);
            writer.Write(CustomCurrencyName);
            writer.Write(CustomCurrencyAbbreviation);
            writer.Write(IsRestrictingItemQuantity);
            writer.Write(RestrictItemVarName);
            writer.Write(RestrictItemQuantity);
            writer.Write(IsRestrictingEquipmentQuantity);
            writer.Write(RestrictEquipmentVarName);
            writer.Write(RestrictEquipmentQuantity);
            writer.Write(IsRestrictingWeightCapacity);
            writer.Write(RestrictWeightVarName);
            writer.Write(RestrictWeightCapacity);
            writer.Write(IsOverridingMoneyLabel);
            writer.Write(MoneyLabel);
        }

        public bool BankSystemInUse() =>
            StoringItems
            || StoringEquipment
            || StoringMoney
            || StoringCustomCurrency;

        public int GetStoredTypesCount()
        {
            var typesCount = 0;

            if (StoringItems)
            {
                typesCount++;
            }

            if (StoringEquipment)
            {
                typesCount++;
            }

            if (StoringMoney)
            {
                typesCount++;
            }

            if (StoringCustomCurrency)
            {
                typesCount++;
            }

            return typesCount;
        }

        public IDictionary<string, string> GetStoredTypesAsDictionary(string moneyName)
        {
            var types = new Dictionary<string, string>();
            
            if (StoringItems)
            {
                types.Add("Items", CategoryTypes.Item.ToString());
            }

            if (StoringEquipment)
            {
                types.Add("Equipment", CategoryTypes.Equipment.ToString());
            }

            if (StoringMoney)
            {
                types.Add(moneyName, CategoryTypes.Money.ToString());
            }

            if (StoringCustomCurrency)
            {
                types.Add(CustomCurrencyName, CategoryTypes.CustomCurrency.ToString());
            }

            return types;
        }
        
        public List<Restriction> GetRestrictionsForCategory(CategoryTypes category)
        {
            var restrictions = new List<Restriction>();

            if (IsRestrictingItemQuantity && category == CategoryTypes.Item)
            {
                restrictions.Add(new Restriction
                {
                    VarName = RestrictItemVarName,
                    Type = RestrictionType.Quantity
                });
            }
            else if (IsRestrictingEquipmentQuantity && category == CategoryTypes.Equipment)
            {
                restrictions.Add(new Restriction
                {
                    VarName = RestrictEquipmentVarName,
                    Type = RestrictionType.Quantity
                });
            }

            if (IsRestrictingWeightCapacity)
            {
                restrictions.Add(new Restriction
                {
                    VarName = RestrictWeightVarName,
                    Type = RestrictionType.Weight
                });
            }

            return restrictions;
        }
    }
}