using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Bakin.Bank_System;
using ThatDaleDudesLibrary;
using Yukar.Common.GameData;
using Yukar.Common.Resource;
using Yukar.Common.Rom;
using Yukar.Engine;
using static Yukar.Common.Rom.MenuSettings;

// @@link ThatDaleDudesLibrary.NET.dll

// @@include BankCache.cs
// @@include BankSettingsChunk.cs
// @@include CurrencyChunk.cs
// @@include ItemEquipmentChunk.cs
// @@include LayoutHandler.cs
// @@include Restriction.cs


namespace Bakin
{
    public class BankSystem : BakinObject
    {
        private const string ShowBankSystemSwitch = "ShowBankSystem";
        private readonly Guid _itemChunkId = new Guid("C4851ED7-6FBA-4F64-8C04-921CE23D7F01");
        private readonly Guid _equipmentChunkId = new Guid("359D097D-1F6F-4E6C-8377-B14448809618");
        private readonly Guid _currencyChunkId = new Guid("A57B5A4F-5443-4858-9EE3-22D332B58D8D");
        private bool _bankDataLoaded;
        private string _lastSavedHashId = string.Empty;

        private ActionTypes _action = ActionTypes.None;
        public static CategoryTypes Category = CategoryTypes.None;

        private IList<SoundResource> _availableSounds;

        private readonly HelperClass _helper = new HelperClass();
        private readonly StopWatch _stopWatch = new StopWatch();
        private readonly BankCache _bankCache = new BankCache();
        private LayoutHandler _layoutHandler;
        private BankSettingsChunk _bankSettings = new BankSettingsChunk();
        private SystemData _system;
        private Party _party;

        public override void Start()
        {
            // This method is called when the character is created.
            
            _bankSettings = _helper.GetChunkData<BankSettingsChunk>(catalog, BankSettingsChunk.ChunkId) ?? new BankSettingsChunk();
            
            if (!_bankSettings.BankSystemInUse())
            {
                _helper.PushLog("Bank System plugin not in use");
                return;
            }
            
            _availableSounds = catalog.getFullList().OfType<SoundResource>().ToList();
            _layoutHandler = new LayoutHandler(GameMain.instance, catalog, _availableSounds, _bankSettings, _helper, _bankCache);

            _layoutHandler.SetupBankCategoryOptionsSize();
            _layoutHandler.SetupBankCategoryOptions();

            // This is here for debugging purposes only and should be left commented out. Using it will wipe the data related to the items stored in your banks. USE AT YOUR OWN RISK
            // BankCache.PurgeBankData(catalog, _itemChunkId, _equipmentChunkId, _currencyChunkId);
        }

        public override void Update()
        {
            // This method is called every frame before this character updates while the character is alive.

            if (!_bankSettings.BankSystemInUse())
            {
                return;
            }

            Initialise();
            HandleGameSaving();

            if (!_system.GetSwitch(ShowBankSystemSwitch))
            {
                return;
            }

            if (_layoutHandler.LayoutDrawer == null && _layoutHandler.IsInState(LayoutHandler.HudState.None))
            {
                mapScene.LockControl();
                _layoutHandler.SetState(LayoutHandler.HudState.OptionSelect);
                _layoutHandler.ShowLayout(_layoutHandler.BankOptions);
            }

            switch (_layoutHandler.CurrentHudState)
            {
                case LayoutHandler.HudState.OptionSelect:
                    BankOptionChecks();
                    break;
                case LayoutHandler.HudState.CategorySelect:
                    BankCategoryOptionChecks();
                    break;
                case LayoutHandler.HudState.Error:
                    ErrorMessageChecks();
                    break;
                case LayoutHandler.HudState.ItemEquipmentSelect:
                    ItemEquipmentSelectionChecks();
                    break;
                case LayoutHandler.HudState.QuantitySelect:
                    BankQuantitySelectionChecks();
                    break;
                case LayoutHandler.HudState.None:
                default:
                    return;
            }
        }

        public override void AfterDraw()
        {
            // This method is called at the end of the 2D drawing process for this frame.

            if (!_bankSettings.BankSystemInUse())
            {
                return;
            }
            
            if (_layoutHandler.IsInState(LayoutHandler.HudState.ItemEquipmentSelect) && _layoutHandler.DrawableIcons.Any())
            {
                foreach (var icon in _layoutHandler.DrawableIcons)
                {
                    Graphics.DrawChipImageSpecifiedSize(icon.IconTex, icon.PosX, icon.PosY, icon.IconX, icon.IconY, 32, 32, icon.R, icon.G, icon.B, 255, 2);
                }
            }

            _layoutHandler.LayoutDrawer?.Update();
            _layoutHandler.LayoutDrawer?.Draw();
        }

        private void HandleGameSaving()
        {
            if (_helper.GameHasBeenSaved(catalog, mapScene) && _stopWatch.ElapsedMilliSecond == 0)
            {
                var hashId = GenerateHash();
                _bankCache.UpdateCache(hashId);
                _bankCache.SaveCacheToCatalog(catalog, _itemChunkId, _equipmentChunkId, _currencyChunkId);
                BankCache.DeleteOldDataFromCatalog(catalog, _helper, _itemChunkId, _equipmentChunkId, _currencyChunkId, _lastSavedHashId);
                _lastSavedHashId = hashId;
                _stopWatch.Start();
            }
            else if (!_helper.GameHasBeenSaved(catalog, mapScene) && _stopWatch.ElapsedMilliSecond != 0)
            {
                _stopWatch.Stop();
                _stopWatch.Reset();
            }
        }

        private string GenerateHash(string playTime = null)
        {
            using (var sha256 = SHA256.Create())
            {
                var metadata = new StringBuilder();
                metadata.Append(_party.GetMoney());
                metadata.Append(_party.MemberCount);
                metadata.Append(_party.ReserveCount);
                metadata.Append(_party.Players[0].hitpoint);
                metadata.Append(_party.Players[0].level);
                metadata.Append(_party.getHeroName(0));
                metadata.Append(_party.Items.Sum(x => x.num));
                metadata.Append(_system.GetVariable(_bankSettings.CustomCurrencyVarName));
                metadata.Append(string.IsNullOrEmpty(playTime) ? _system.GetPlayTime() : playTime);

                var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(metadata.ToString()));
                return Convert.ToBase64String(hashBytes);
            }
        }

        private void BankOptionChecks()
        {
            if (!_layoutHandler.LayoutReady)
            {
                return;
            }

            if (_helper.CancelButtonPressed())
            {
                _helper.PlaySound(catalog, _layoutHandler.CancelSeName, availableSounds: _availableSounds);
                _layoutHandler.ReleaseLayout();
                _system.SetSwitch(ShowBankSystemSwitch, false);
                mapScene.UnlockControl();
                _layoutHandler.SetState(LayoutHandler.HudState.None);
                return;
            }

            if (_helper.ActionButtonPressed())
            {
                _helper.PlaySound(catalog, _layoutHandler.DecideSeName, availableSounds: _availableSounds);
                _layoutHandler.SetState(LayoutHandler.HudState.CategorySelect);

                _action = _layoutHandler.LayoutDrawer.GetSelectIndex() == 0
                    ? ActionTypes.Deposit
                    : ActionTypes.Withdraw;

                _layoutHandler.ChangeLayoutTo(_layoutHandler.CategorySelection);
            }
        }

        private void BankCategoryOptionChecks()
        {
            if (!_layoutHandler.LayoutReady)
            {
                return;
            }

            if (_helper.CancelButtonPressed())
            {
                _helper.PlaySound(catalog, _layoutHandler.CancelSeName, availableSounds: _availableSounds);
                _layoutHandler.ChangeLayoutTo(_layoutHandler.BankOptions);
                _layoutHandler.SetState(LayoutHandler.HudState.OptionSelect);
                return;
            }

            if (_helper.ActionButtonPressed())
            {
                _helper.PlaySound(catalog, _layoutHandler.DecideSeName, availableSounds: _availableSounds);
                Category = GetSelectedCategory();

                if (!HasAnyOfSelectedCategory())
                {
                    var message = $"You have nothing of the selected category to {_action.ToString().ToLower()}";
                    Category = CategoryTypes.None;
                    _layoutHandler.SetState(LayoutHandler.HudState.Error);
                    _layoutHandler.UpdateWarningPopupMessage(message);
                    _layoutHandler.ChangeLayoutTo(_layoutHandler.NothingOfCategory);
                    return;
                }

                if (Category == CategoryTypes.Money || Category == CategoryTypes.CustomCurrency)
                {
                    var currencyAvailable = GetCurrencyAvailable();
                    _layoutHandler.SetState(LayoutHandler.HudState.QuantitySelect);
                    _layoutHandler.UpdateQuantityAvailableContents(currencyAvailable, _action);
                    _layoutHandler.UpdateQuantityText(_action);
                    _layoutHandler.ChangeLayoutTo(_layoutHandler.QuantitySelection);
                }
                else if (Category == CategoryTypes.Item || Category == CategoryTypes.Equipment)
                {
                    OpenItemEquipmentSelectionScreen();
                }
                else
                {
                    _helper.PushLog("Bank System: Category is in an invalid state");
                    _layoutHandler.ReleaseLayout();
                    _layoutHandler.SetState(LayoutHandler.HudState.None);
                    _system.SetSwitch(ShowBankSystemSwitch, false);
                }
            }
        }

        private void ErrorMessageChecks()
        {
            if (!_helper.CancelButtonPressed() && !_helper.ActionButtonPressed())
            {
                return;
            }
            
            _helper.PlaySound(catalog, _layoutHandler.DecideSeName, availableSounds: _availableSounds);

            if (Category != CategoryTypes.None)
            {
                OpenItemEquipmentSelectionScreen();
                _layoutHandler.LayoutDrawer.SetSelectIndex(_layoutHandler.CurrentIndex);
            }
            else
            {
                _layoutHandler.SetState(LayoutHandler.HudState.CategorySelect);
                _layoutHandler.ChangeLayoutTo(_layoutHandler.CategorySelection);
            }
        }

        private void ItemEquipmentSelectionChecks()
        {
            if (_helper.CancelButtonPressed())
            {
                _helper.PlaySound(catalog, _layoutHandler.CancelSeName, availableSounds: _availableSounds);
                _layoutHandler.SetState(LayoutHandler.HudState.CategorySelect);
                _layoutHandler.ChangeLayoutTo(_layoutHandler.CategorySelection);
                _layoutHandler.CurrentPageNumber = 1;
                return;
            }

            if (_helper.RightButtonPressed() && _layoutHandler.MaximumPages > 1)
            {
                _layoutHandler.CurrentPageNumber = _layoutHandler.CurrentPageNumber < _layoutHandler.MaximumPages
                    ? _layoutHandler.CurrentPageNumber + 1
                    : 1;
                _layoutHandler.PopulateObjectsList(_party, _action, Category);
            }
            else if (_helper.LeftButtonPressed() && _layoutHandler.MaximumPages > 1)
            {
                _layoutHandler.CurrentPageNumber = _layoutHandler.CurrentPageNumber > 1
                    ? _layoutHandler.CurrentPageNumber - 1
                    : _layoutHandler.MaximumPages;
                _layoutHandler.PopulateObjectsList(_party, _action, Category);
            }

            if (_helper.ActionButtonPressed())
            {
                _layoutHandler.CurrentIndex = _layoutHandler.LayoutDrawer.GetSelectIndex();
                var selectedMenuItem = _layoutHandler.LayoutDrawer.GetSelectMenuItem();
                var quantity = GetSelectedItemQuantity(selectedMenuItem);
                var limitReachedWithMessage = CheckLimitAndGetMessage();

                if (limitReachedWithMessage.Item1)
                {
                    _helper.PlaySound(catalog, _layoutHandler.CancelSeName, availableSounds: _availableSounds);                  
                    _layoutHandler.SetState(LayoutHandler.HudState.Error);
                    _layoutHandler.UpdateWarningPopupMessage(limitReachedWithMessage.Item2);
                    _layoutHandler.ChangeLayoutTo(_layoutHandler.NothingOfCategory);
                    return;
                }
                
                _helper.PlaySound(catalog, _layoutHandler.DecideSeName, availableSounds: _availableSounds);
                _layoutHandler.SelectedMenuItem = new Tuple<MenuItem, int>(selectedMenuItem, quantity);
                _layoutHandler.UpdateQuantityText(_action);
                _layoutHandler.UpdateQuantityAvailableContents(quantity, _action);
                _layoutHandler.SetState(LayoutHandler.HudState.QuantitySelect);
                _layoutHandler.ChangeLayoutTo(_layoutHandler.QuantitySelection);
                return;
            }

            SetHighlightedItemEquipmentDetails();
            _layoutHandler.CurrentIndex = _layoutHandler.LayoutDrawer.GetSelectIndex();
        }
        
        private Tuple<bool, string> CheckLimitAndGetMessage(int? quantity = null)
        {
            var restrictions = _bankSettings.GetRestrictionsForCategory(Category);
            
            if (!restrictions.Any())
            {
                return new Tuple<bool, string>(false, string.Empty);
            }

            foreach (var restriction in restrictions)
            {
                double? valueToAdd = quantity;
                
                if (restriction.Type == RestrictionType.Weight && quantity.HasValue)
                {
                    var menuItem = _layoutHandler.SelectedMenuItem.Item1;
                    var romItemIdString = _helper.GetTagContents(_helper.GetTag(menuItem.SearchTag, "$itemid"));
                    var weightPerUnit = GetWeightPerUnitForId(romItemIdString);
                    
                    valueToAdd *= (double?) weightPerUnit;
                }
                
                var depositedAmountAndLimit = _bankCache.GetDepositedAmountAndLimit(restriction, Category, _system);
                var depositedAmount = depositedAmountAndLimit.Item1 + valueToAdd ?? 0;
                var limit = depositedAmountAndLimit.Item2;

                if (depositedAmount > limit)
                {
                    var firstSentence = Category == CategoryTypes.Item
                        ? "Cannot store items."
                        : "Cannot store equipment.";

                    var secondSentence = quantity.HasValue
                        ? $"The selected amount exceeds the {restriction.TypeAsString} limit."
                        : $"The {restriction.TypeAsString} limit has been reached.";
                    
                    return new Tuple<bool, string>(true, $"{firstSentence} {secondSentence}");
                }
            }
            
            return new Tuple<bool, string>(false, string.Empty);
        }

        private void SetHighlightedItemEquipmentDetails()
        {
            if (_layoutHandler.CurrentIndex == _layoutHandler.LayoutDrawer.GetSelectIndex())
            {
                return;
            }
            
            var menuItem = _layoutHandler.LayoutDrawer.GetSelectMenuItem();
            var romItem = catalog.getItemFromName<NItem>(menuItem.name);

            _layoutHandler.UpdateItemEquipmentDetails(menuItem.name, romItem.description);
        }

        private void BankQuantitySelectionChecks()
        {
            if (_helper.CancelButtonPressed())
            {
                _helper.PlaySound(catalog, _layoutHandler.CancelSeName, availableSounds: _availableSounds);

                if (Category == CategoryTypes.CustomCurrency || Category == CategoryTypes.Money)
                {
                    Category = CategoryTypes.None;
                    _layoutHandler.SetState(LayoutHandler.HudState.CategorySelect);
                    _layoutHandler.ChangeLayoutTo(_layoutHandler.CategorySelection);
                    return;
                }

                _layoutHandler.SetState(LayoutHandler.HudState.ItemEquipmentSelect);
                _layoutHandler.ChangeLayoutTo(_layoutHandler.ItemEquipmentSelection);
                _layoutHandler.PopulateObjectsList(_party, _action, Category);
                return;
            }

            if (_helper.ActionButtonPressed() && _layoutHandler.LayoutDrawer.GetSelectIndex() != 6)
            {
                HandleQuantityIncrement();
            }
            else if (_helper.ActionButtonPressed() && _layoutHandler.LayoutDrawer.GetSelectIndex() == 6)
            {
                if (_action == ActionTypes.Deposit)
                {
                    var limitReachedWithMessage = CheckLimitAndGetMessage(GetCurrentQuantityInt());

                    if (limitReachedWithMessage.Item1)
                    {
                        _helper.PlaySound(catalog, _layoutHandler.CancelSeName, availableSounds: _availableSounds);                  
                        _layoutHandler.SetState(LayoutHandler.HudState.Error);
                        _layoutHandler.UpdateWarningPopupMessage(limitReachedWithMessage.Item2);
                        _layoutHandler.ChangeLayoutTo(_layoutHandler.NothingOfCategory);
                        return;
                    }
                }
                
                var soundEffectToPlay = Category == CategoryTypes.Money || Category == CategoryTypes.CustomCurrency
                    ? _layoutHandler.CoinSeName
                    : _layoutHandler.DecideSeName;

                _helper.PlaySound(catalog, soundEffectToPlay, availableSounds: _availableSounds);
                UpdateBankData();
                
                if (Category == CategoryTypes.CustomCurrency || Category == CategoryTypes.Money)
                {
                    Category = CategoryTypes.None;
                    _layoutHandler.SetState(LayoutHandler.HudState.CategorySelect);
                    _layoutHandler.ChangeLayoutTo(_layoutHandler.CategorySelection);
                    return;
                }
                
                OpenItemEquipmentSelectionScreen();
            }
        }

        private int GetCurrencyAvailable()
        {
            if (_action == ActionTypes.Deposit)
            {
                return Category == CategoryTypes.Money
                    ? _party.GetMoney()
                    : (int)_system.GetVariable(_bankSettings.CustomCurrencyVarName);
            }

            return Category == CategoryTypes.Money
                ? _bankCache.CurrencyChunk.Money
                : _bankCache.CurrencyChunk.CustomCurrency;
        }

        private void Initialise()
        {
            if (_system == null)
            {
                _system = GameMain.instance?.data?.system;
                return;
            }

            if (_party == null)
            {
                _party = GameMain.instance?.data.party;
            }

            if (mapChr.isCommonEvent && mapScene == null)
            {
                mapScene = GameMain.instance?.mapScene;
            }

            if (_system.getHour() == 0 && _system.getMinute() == 0 && _system.getSecond() <= 1)
            {
                SetupBankRestrictions();
            }

            if (!_bankDataLoaded)
            {
                var playTimes = GeneratePlayTimeVariances();
                var hashIds = playTimes.Select(GenerateHash).ToList();
                _bankCache.ItemChunks = _helper.GetChunkList<ItemEquipmentChunk>(catalog, _itemChunkId).Where(x => hashIds.Contains(x.HashId)).ToList();
                _bankCache.EquipmentChunks = _helper.GetChunkList<ItemEquipmentChunk>(catalog, _equipmentChunkId).Where(x => hashIds.Contains(x.HashId)).ToList();
                _bankCache.CurrencyChunk = _helper.GetChunkList<CurrencyChunk>(catalog, _currencyChunkId).FirstOrDefault(x => hashIds.Contains(x.HashId));
                
                _bankDataLoaded = true;
            }
        }

        private void SetupBankRestrictions()
        {
            if (_bankSettings.IsRestrictingItemQuantity)
            {
                _system.SetVariable(_bankSettings.RestrictItemVarName, _bankSettings.RestrictItemQuantity);
            }

            if (_bankSettings.IsRestrictingEquipmentQuantity)
            {
                _system.SetVariable(_bankSettings.RestrictEquipmentVarName, _bankSettings.RestrictEquipmentQuantity);
            }

            if (_bankSettings.IsRestrictingWeightCapacity)
            {
                _system.SetVariable(_bankSettings.RestrictWeightVarName, _bankSettings.RestrictWeightCapacity);
            }
        }

        private List<string> GeneratePlayTimeVariances()
        {
            // This method generates a list of play time variances (due to "time-slipping")
            
            var hour = _system.getHour();
            var minute = _system.getMinute();
            var second = _system.getSecond();

            var playTimes = new List<string>
            {
                $"{hour:00}:{minute:00}:{second:00}",
                $"{hour:00}:{minute:00}:{second + 1:00}",
                $"{hour:00}:{minute:00}:{second + 2:00}"
            };

            switch (second - 1)
            {
                // Minute goes back by 1 but hour does not
                case -1 when minute - 1 != -1:
                    playTimes.Add($"{hour:00}:{minute - 1:00}:{59:00}");
                    break;
                // Minute goes back by 1 and so does the hour 
                case -1 when minute - 1 == -1:
                    playTimes.Add($"{hour - 1:00}:{59:00}:{59:00}");
                    break;
                default:
                    playTimes.Add($"{hour:00}:{minute:00}:{second - 1:00}");
                    break;
            }
            
            switch (second - 2)
            {
                case -1 when minute - 1 != -1:
                    playTimes.Add($"{hour:00}:{minute - 1:00}:{59:00}");
                    break;
                case -1 when minute - 1 == -1:
                    playTimes.Add($"{hour - 1:00}:{59:00}:{59:00}");
                    break;
                case -2 when minute - 1 != -1:
                    playTimes.Add($"{hour:00}:{minute - 1:00}:{58:00}");
                    break;
                case -2 when minute - 1 == -1:
                    playTimes.Add($"{hour - 1:00}:{59:00}:{58:00}");
                    break;
                default:
                    playTimes.Add($"{hour:00}:{minute:00}:{second - 2:00}");
                    break;
            }
            
            return playTimes;
        }

        private bool HasAnyOfSelectedCategory()
        {
            if (_action == ActionTypes.Deposit)
            {
                switch (Category)
                {
                    case CategoryTypes.Money:
                        return _party.GetMoney() > 0;

                    case CategoryTypes.CustomCurrency:
                        var currentCurrency = _system.GetVariable(_bankSettings.CustomCurrencyVarName);
                        return currentCurrency > 0;
                    case CategoryTypes.Item:
                        var itemsInInventory = _party.Items.Where(x => !x.item.IsWeapon && !x.item.IsArmor);
                        return itemsInInventory.Any();
                    case CategoryTypes.Equipment:
                        var equipmentInInventory = _party.Items.Where(x => x.item.IsWeapon || x.item.IsArmor);
                        return equipmentInInventory.Any();
                }
            }
            else
            {
                switch (Category)
                {
                    case CategoryTypes.Money:
                    case CategoryTypes.CustomCurrency:
                        return HasCurrencyChunk();
                    case CategoryTypes.Item:
                        return _bankCache.ItemChunks.Any();
                    case CategoryTypes.Equipment:
                        return _bankCache.EquipmentChunks.Any();
                }
            }

            return false;
        }

        private bool HasCurrencyChunk()
        {
            var chunkData = _bankCache.CurrencyChunk;

            if (chunkData == null)
            {
                return false;
            }
            
            return Category == CategoryTypes.Money
                ? chunkData.Money > 0
                : chunkData.CustomCurrency > 0;
        }

        private CategoryTypes GetSelectedCategory()
        {
            if (_layoutHandler.LayoutDrawer == null)
            {
                return CategoryTypes.None;
            }

            var selectedMenuItem = _layoutHandler.LayoutDrawer.GetSelectMenuItem();
            var selectedCategoryString = _helper.GetTagContents(_helper.GetTag(selectedMenuItem.SearchTag, "$category"));

            return Enum.TryParse<CategoryTypes>(selectedCategoryString, true, out var category)
                ? category
                : CategoryTypes.None;
        }

        private void HandleQuantityIncrement()
        {
            if (_layoutHandler.QuantityString == null)
            {
                _helper.PushLog("Bank System: Quantity string is null");
                return;
            }

            var currentValue = GetCurrentQuantityInt();

            switch (_layoutHandler.LayoutDrawer.GetSelectIndex())
            {
                case 0:
                    currentValue += 1;
                    break;
                case 1:
                    currentValue += 10;
                    break;
                case 2:
                    currentValue += 100;
                    break;
                case 3:
                    currentValue -= 1;
                    break;
                case 4:
                    currentValue -= 10;
                    break;
                case 5:
                    currentValue -= 100;
                    break;
            }

            int maxValue;

            if (Category == CategoryTypes.Money || Category == CategoryTypes.CustomCurrency)
            {
                maxValue = GetMaxCurrencyValue();
            }
            else
            {
                maxValue = _layoutHandler.SelectedMenuItem.Item2;
            }

            if (currentValue < 1)
            {
                currentValue = 1;
            }
            else if (currentValue > maxValue)
            {
                currentValue = maxValue;
            }

            _layoutHandler.QuantityString.text = currentValue.ToString();
            _layoutHandler.QuantityString.PropertyChanged?.Invoke();
        }

        private int GetMaxCurrencyValue()
        {
            var customCurrency = _system.GetVariable(_bankSettings.CustomCurrencyVarName);

            if (_action == ActionTypes.Deposit)
            {
                return Category == CategoryTypes.Money
                    ? _party.GetMoney()
                    : (int)Math.Floor(customCurrency);
            }

            var chunkData = _bankCache.CurrencyChunk;
            return Category == CategoryTypes.Money
                ? chunkData.Money
                : chunkData.CustomCurrency;
        }

        private int GetCurrentQuantityInt()
        {
            var currentValueString = _layoutHandler.QuantityString.text;
            return int.TryParse(currentValueString, out var value) ? value : 1;
        }

        private void UpdateBankData()
        {
            switch (Category)
            {
                case CategoryTypes.Money:
                case CategoryTypes.CustomCurrency:
                    HandleCurrencyUpdate();
                    break;
                case CategoryTypes.Item:
                case CategoryTypes.Equipment:
                {
                    var menuItem = _layoutHandler.SelectedMenuItem.Item1;
                    var romItemIdString = _helper.GetTagContents(_helper.GetTag(menuItem.SearchTag, "$itemid"));
                    HandleItemEquipmentUpdate(romItemIdString, menuItem.name);
                    break;
                }
            }
        }

        private void HandleCurrencyUpdate()
        {
            var chunkData = _bankCache.CurrencyChunk ?? new CurrencyChunk
            {
                Money = 0,
                CustomCurrency = 0,
                HashId = _lastSavedHashId
            };

            var quantity = GetCurrentQuantityInt();

            switch (Category)
            {
                case CategoryTypes.Money when _action == ActionTypes.Deposit:
                    chunkData.Money += quantity;
                    _party.SubtractMoney(quantity);
                    break;
                case CategoryTypes.Money when _action == ActionTypes.Withdraw:
                    chunkData.Money -= quantity;
                    _party.AddMoney(quantity);
                    break;
                case CategoryTypes.CustomCurrency when _action == ActionTypes.Deposit:
                {
                    chunkData.CustomCurrency += quantity;
                    var currentCurrency = _system.GetVariable(_bankSettings.CustomCurrencyVarName);
                    _system.SetVariable(_bankSettings.CustomCurrencyVarName, currentCurrency - quantity);
                    break;
                }
                case CategoryTypes.CustomCurrency when _action == ActionTypes.Withdraw:
                {
                    chunkData.CustomCurrency -= quantity;
                    var currentCurrency = _system.GetVariable(_bankSettings.CustomCurrencyVarName);
                    _system.SetVariable(_bankSettings.CustomCurrencyVarName, currentCurrency + quantity);
                    break;
                }
            }

            _bankCache.CurrencyChunk = chunkData;
        }

        private void HandleItemEquipmentUpdate(string romItemIdString, string romItemName)
        {
            var amountToDepositWithdraw = GetCurrentQuantityInt();
            var chunkList = Category == CategoryTypes.Item
                ? _bankCache.ItemChunks
                : _bankCache.EquipmentChunks;

            var itemChunk = chunkList.FirstOrDefault(x => x.GuidString == romItemIdString);
            var romItem = catalog.getItemFromGuid<NItem>(Guid.Parse(romItemIdString));
            var itemStack = _party.GetItemStack(romItem.guId);

            if (_action == ActionTypes.Deposit)
            {
                if (amountToDepositWithdraw >= itemStack.num)
                {
                    _party.RemoveItem(itemStack);
                }
                else
                {
                    _party.SetItemNum(itemStack.BaseItemId, itemStack.num - amountToDepositWithdraw);
                }

                if (itemChunk == null)
                {
                    itemChunk = new ItemEquipmentChunk
                    {
                        GuidString = romItemIdString,
                        Name = romItemName,
                        Quantity = amountToDepositWithdraw,
                        HashId = _lastSavedHashId,
                        WeightPerUnit = GetWeightPerUnitForId(romItemIdString)
                    };
                }
                else
                {
                    itemChunk.Quantity += amountToDepositWithdraw;
                    chunkList.Remove(itemChunk);
                }

                chunkList.Add(itemChunk);
            }
            else if (_action == ActionTypes.Withdraw)
            {
                if (itemChunk == null)
                {
                    _helper.PushLog("Bank System: Item chunk not found. Unable to withdraw");
                    return;
                }

                if (itemStack == null)
                {
                    _party.AddItem(Guid.Parse(romItemIdString), amountToDepositWithdraw);
                }
                else
                {
                    _party.SetItemNum(itemStack.BaseItemId, itemStack.num + amountToDepositWithdraw);
                }

                itemChunk.Quantity -= amountToDepositWithdraw;
                chunkList.Remove(itemChunk);

                if (itemChunk.Quantity > 0)
                {
                    chunkList.Add(itemChunk);
                }
            }

            if (Category == CategoryTypes.Item)
            {
                _bankCache.ItemChunks = chunkList;
            }
            else
            {
                _bankCache.EquipmentChunks = chunkList;
            }
        }

        private int GetSelectedItemQuantity(MenuItem menuItem)
        {
            var romItemId = new Guid(_helper.GetTagContents(_helper.GetTag(menuItem.SearchTag, "$itemid")));

            switch (Category)
            {
                case CategoryTypes.Item when _action == ActionTypes.Deposit:
                case CategoryTypes.Equipment when _action == ActionTypes.Deposit:
                    return _party.GetItemStack(romItemId).num;

                case CategoryTypes.Item when _action == ActionTypes.Withdraw:
                case CategoryTypes.Equipment when _action == ActionTypes.Withdraw:
                {
                    var chunkList = Category == CategoryTypes.Item
                        ? _bankCache.ItemChunks
                        : _bankCache.EquipmentChunks;

                    var romItem = chunkList.FirstOrDefault(x => new Guid(x.GuidString) == romItemId);
                    return romItem?.Quantity ?? 0;
                }
            }

            return 0;
        }

        private void OpenItemEquipmentSelectionScreen()
        {
            _layoutHandler.CurrentIndex = -1;
            _layoutHandler.UpdateRestrictionsVisibility(_action);
            _layoutHandler.UpdateRestrictionContent(_action, Category, _system);
            _layoutHandler.SetState(LayoutHandler.HudState.ItemEquipmentSelect);
            _layoutHandler.ChangeLayoutTo(_layoutHandler.ItemEquipmentSelection);
            _layoutHandler.PopulateObjectsList(_party, _action, Category);
        }

        private decimal GetWeightPerUnitForId(string idString)
        {
            var romItemId = Guid.Parse(idString);
            var romItem = catalog.getItemFromGuid<NItem>(romItemId);
            var itemHasWeight = _bankSettings.IsRestrictingWeightCapacity && _helper.ItemHasTag(romItem, "$weight");
            
            return itemHasWeight && decimal.TryParse(_helper.GetTagContents(romItem, "$weight"), out var weight)
                ? weight
                : 0;
        }
    }

    public enum ActionTypes
    {
        None,
        Deposit,
        Withdraw
    }

    public enum CategoryTypes
    {
        None,
        Item,
        Equipment,
        Money,
        CustomCurrency
    }
}