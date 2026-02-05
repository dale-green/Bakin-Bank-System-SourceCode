using System;
using System.Collections.Generic;
using System.Linq;
using ThatDaleDudesLibrary;
using Yukar.Common;
using Yukar.Common.GameData;
using Yukar.Common.Rom;

namespace Bakin.Bank_System
{
    public class BankCache
    {
        public List<ItemEquipmentChunk> ItemChunks { get; set; } = new List<ItemEquipmentChunk>();
        public List<ItemEquipmentChunk> EquipmentChunks { get; set; } = new List<ItemEquipmentChunk>();
        public CurrencyChunk CurrencyChunk { get; set; } = new CurrencyChunk();

        public static void PurgeBankData(Catalog catalog, Guid itemChunkId, Guid equipmentChunkId, Guid currencyChunkId)
        {
            var itemExtraChunks = catalog.getFilteredExtraChunkList(itemChunkId);
            var equipmentExtraChunks = catalog.getFilteredExtraChunkList(equipmentChunkId);
            var currencyExtraChunks = catalog.getFilteredExtraChunkList(currencyChunkId);

            if (itemExtraChunks.Count > 0)
            {
                foreach (var itemExtraChunk in itemExtraChunks)
                {
                    catalog.deleteItem(itemExtraChunk);
                }
            }

            if (equipmentExtraChunks.Count > 0)
            {
                foreach (var equipmentExtraChunk in equipmentExtraChunks)
                {
                    catalog.deleteItem(equipmentExtraChunk);
                }
            }

            if (currencyExtraChunks.Count > 0)
            {
                foreach (var currencyExtraChunk in currencyExtraChunks)
                {
                    catalog.deleteItem(currencyExtraChunk);
                }
            }
        }

        public void SaveCacheToCatalog(Catalog catalog, Guid itemChunkId, Guid equipmentChunkId, Guid currencyChunkId)
        {
            if (ItemChunks.Count > 0)
            {
                foreach (var itemChunk in ItemChunks)
                {
                    var extraChunk = new ExtraChunk(itemChunkId);
                    extraChunk.writeChunk(itemChunk);
                    catalog.addItem(extraChunk);
                }
            }

            if (EquipmentChunks.Count > 0)
            {
                foreach (var equipmentChunk in EquipmentChunks)
                {
                    var extraChunk = new ExtraChunk(equipmentChunkId);
                    extraChunk.writeChunk(equipmentChunk);
                    catalog.addItem(extraChunk);
                }
            }

            if (CurrencyChunk != null)
            {
                var extraChunk = new ExtraChunk(currencyChunkId);
                extraChunk.writeChunk(CurrencyChunk);
                catalog.addItem(extraChunk);
            }
        }

        public void UpdateCache(string hashId)
        {
            foreach (var itemChunk in ItemChunks)
            {
                itemChunk.HashId = hashId;
            }

            foreach (var equipmentChunk in EquipmentChunks)
            {
                equipmentChunk.HashId = hashId;
            }

            if (CurrencyChunk != null)
            {
                CurrencyChunk.HashId = hashId;
            }
        }

        public static void DeleteOldDataFromCatalog(Catalog catalog, HelperClass helper, Guid itemChunkId, Guid equipmentChunkId, Guid currencyChunkId, string hashId)
        {
            if (string.IsNullOrEmpty(hashId))
            {
                return;
            }
            
            var allItemChunks = helper.GetChunkList<ItemEquipmentChunk>(catalog, itemChunkId);
            var allEquipmentChunks = helper.GetChunkList<ItemEquipmentChunk>(catalog, equipmentChunkId);
            var allItemEquipmentChunks = allItemChunks.Concat(allEquipmentChunks).ToList();
            var allCurrencyChunks = helper.GetChunkList<CurrencyChunk>(catalog, currencyChunkId);
            
            var itemEquipmentChunksToDelete = allItemEquipmentChunks.Where(x => x.HashId == hashId).ToList();
            var currencyChunksToDelete = allCurrencyChunks.Where(x => x.HashId == hashId).ToList();

            PurgeBankData(catalog, itemChunkId, equipmentChunkId, currencyChunkId);
            
            foreach (var itemChunk in allItemEquipmentChunks.Except(itemEquipmentChunksToDelete))
            {
                var extraChunk = new ExtraChunk(itemChunkId);
                extraChunk.writeChunk(itemChunk);
                catalog.addItem(extraChunk);
            }

            foreach (var currencyChunk in allCurrencyChunks.Except(currencyChunksToDelete))
            {
                var extraChunk = new ExtraChunk(equipmentChunkId);
                extraChunk.writeChunk(currencyChunk);
                catalog.addItem(extraChunk);
            }
        }
        
        public Tuple<double, double> GetDepositedAmountAndLimit(Restriction restriction, CategoryTypes category, SystemData system)
        {
            var capacityVarName = restriction.VarName;
            var capacity = system.GetVariable(capacityVarName);
            
            if (restriction.Type == RestrictionType.Quantity)
            {
                var existingDepositedQuantity = category == CategoryTypes.Item
                    ? ItemChunks.Sum(x => x.Quantity)
                    : EquipmentChunks.Sum(x => x.Quantity);

                return new Tuple<double, double>(existingDepositedQuantity, capacity);
            }
            
            var itemsAndEquipment = ItemChunks.Concat(EquipmentChunks).ToList();
            var existingDepositedWeight = (double) itemsAndEquipment.Sum(x => x.WeightPerUnit * x.Quantity);

            return new Tuple<double, double>(existingDepositedWeight, capacity);
        }
    }
}