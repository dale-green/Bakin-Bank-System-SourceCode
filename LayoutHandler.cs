using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using ThatDaleDudesLibrary;
using Yukar.Common;
using Yukar.Common.GameData;
using Yukar.Common.Resource;
using Yukar.Common.Rom;
using Yukar.Engine;
using static Yukar.Common.Rom.LayoutProperties;
using static Yukar.Common.Rom.MenuSettings;

namespace Bakin.Bank_System
{
    public class LayoutHandler
    {
        private const int MaxObjectsPerPage = 13;
        public int MaximumPages;
        public int CurrentPageNumber = 1;
        public Tuple<MenuItem, int> SelectedMenuItem;
        public int CurrentIndex = -1;

        public readonly string DecideSeName;
        public readonly string CancelSeName;
        public readonly string CoinSeName;

        public HudState CurrentHudState { get; private set; } = HudState.None;
        public bool LayoutReady;

        public LayoutDrawer LayoutDrawer;

        #region Layout Nodes

        public LayoutNode BankOptions;
        public LayoutNode CategorySelection;
        public LayoutNode ItemEquipmentSelection;
        public LayoutNode QuantitySelection;
        public LayoutNode NothingOfCategory;

        #endregion

        #region Menu Items

        private MenuItem _bankCategoryOptions;

        private MenuItem _quantityTitleText;
        private MenuItem _quantityHelperText;
        public MenuItem QuantityString;

        public readonly IList<DrawableIcon> DrawableIcons = new List<DrawableIcon>();
        private MenuItem _itemEquipmentContainer;
        private MenuItem _itemEquipmentSelectionTitle;
        private MenuItem _itemEquipmentDetailsContainer;
        private MenuItem _detailsHeader;
        private MenuItem _detailsBody;
        private MenuItem _restrictionsContainer;
        private MenuItem _pageLabel;
        private MenuItem _currentPageLabel;
        private MenuItem _pageSeparator;
        private MenuItem _maxPageLabel;

        private MenuItem _currencyAvailableContainer;
        private MenuItem _quantityAvailableHeader;
        private MenuItem _quantityAvailable;
        private MenuItem _nothingOfCategoryMessage;

        #endregion

        private readonly GameMain _instance;
        private readonly Catalog _catalog;
        private readonly BankSettingsChunk _bankSettings;
        private readonly HelperClass _helper;
        private readonly BankCache _bankCache;

        public LayoutHandler(GameMain instance, Catalog catalog, IList<SoundResource> availableSounds, BankSettingsChunk bankSettings, HelperClass helper, BankCache bankCache)
        {
            _instance = instance;
            _catalog = catalog;
            _bankSettings = bankSettings;
            _helper = helper;
            _bankCache = bankCache;

            var gameSettings = catalog.getGameSettings();
            DecideSeName = availableSounds.FirstOrDefault(x => x.guId == gameSettings.seDecide)?.Name;
            CancelSeName = availableSounds.FirstOrDefault(x => x.guId == gameSettings.seCancel)?.Name;
            CoinSeName = availableSounds.FirstOrDefault(x => x.guId == gameSettings.seBuy)?.Name ?? DecideSeName;

            InitialiseLayoutNodes();

            InitialiseBankCategoryMenuItems();
            InitialiseItemEquipmentMenuItems();
            InitialiseQuantityMenuItems();
            InitialiseCurrencyMenuItems();
            InitialiseNothingOfCategoryMenuItems();
        }

        public void ShowLayout(LayoutNode node)
        {
            if (node == null)
            {
                return;
            }

            LayoutDrawer = new LayoutDrawer(_instance, _catalog, node);
            LayoutDrawer.Show();

            LayoutDrawer.SetSelectIndex(0);
            LayoutReady = true;
        }

        public void ReleaseLayout()
        {
            LayoutDrawer?.Release();
            LayoutDrawer = null;
            LayoutReady = false;
        }

        public void ChangeLayoutTo(LayoutNode node)
        {
            DrawableIcons.Clear();
            ReleaseLayout();
            ShowLayout(node);
        }

        public bool IsInState(HudState state) => CurrentHudState == state;
        public void SetState(HudState state) => CurrentHudState = state;

        public void SetupBankCategoryOptionsSize()
        {
            // This function sets the vertical height of the bank category selection screen based on the enabled storage types

            if (_bankCategoryOptions == null)
            {
                return;
            }

            var verticalSize = 110f;
            var storedTypesCount = _bankSettings.GetStoredTypesCount();

            for (var i = 1; i < storedTypesCount; i++)
            {
                verticalSize += 42;
            }

            _bankCategoryOptions.size = new Vector2(_bankCategoryOptions.size.X, verticalSize);
        }

        public void SetupBankCategoryOptions()
        {
            // This function determines which options are display on the Bank Category selection screen

            if (_bankCategoryOptions == null)
            {
                _helper.PushLog("Bank System: Cannot update bank category options as _bankCategoryOptions is null");
                return;
            }

            _bankCategoryOptions.subItems.Clear();

            var moneyName = _bankSettings.IsOverridingMoneyLabel
                ? _bankSettings.MoneyLabel
                : _catalog.getGameSettings().glossary.moneyName;
            var typesInUse = _bankSettings.GetStoredTypesAsDictionary(moneyName);

            foreach (var typeInUse in typesInUse)
            {
                _bankCategoryOptions.subItems.Add(new MenuItem
                {
                    layoutType = MenuItem.LayoutType.MENU_SUB_CONTAINER,
                    itemType = MenuItem.ItemType.CONTAINER,
                    posType = MenuItem.PosType.MANUAL,
                    sizeType = MenuItem.SizeType.MANUAL,
                    name = typeInUse.Key,
                    SearchTag = $"$Category({typeInUse.Value})",
                    displayType = MenuItem.DisplayType.TEXT_WITH_ICON,
                    subItems = new List<MenuItem>
                    {
                        new MenuItem
                        {
                            layoutType = MenuItem.LayoutType.TEXT_PANEL,
                            itemType = MenuItem.ItemType.CONTAINER,
                            posType = MenuItem.PosType.MANUAL,
                            sizeType = MenuItem.SizeType.MANUAL,
                            name = typeInUse.Key,
                            text = typeInUse.Key,
                            textColor = "#FFFFFFFF",
                            displayType = MenuItem.DisplayType.TEXT_WITH_ICON,
                            size = new Vector2(268, 40),
                            scale = new Vector2(1),
                            origin = MenuItem.Origin.TopLeft,
                            offset = new Vector2(0, 0),
                            useClipping = false,
                            useMultiLineText = false
                        }
                    },
                    clippingWithParent = true
                });
            }
        }

        public void UpdateQuantityText(ActionTypes action)
        {
            if (_quantityHelperText == null)
            {
                _helper.PushLog("Bank System: Quantity helper text is null");
                return;
            }

            _quantityTitleText.text = action.ToString();
            _quantityHelperText.text = $"Select the amount to {action.ToString().ToLower()}";
        }

        public void UpdateQuantityAvailableContents(int quantity, ActionTypes action)
        {
            QuantityString.text = "1";
            _quantityAvailableHeader.text = $"Amount available to {action.ToString().ToLower()}:";
            _quantityAvailable.text = quantity.ToString();
        }

        public void UpdateWarningPopupMessage(string message)
        {
            if (_nothingOfCategoryMessage == null)
            {
                _helper.PushLog("Bank System: Nothing of category message is null");
                return;
            }

            _nothingOfCategoryMessage.text = message;
        }

        public void PopulateObjectsList(Party party, ActionTypes action, CategoryTypes category)
        {
            if (_itemEquipmentContainer == null)
            {
                _helper.PushLog("Bank System: Item/Equipment container is null");
                return;
            }

            _itemEquipmentSelectionTitle.text = $"What do you want to {action.ToString().ToLower()}?";

            var menuItemsToShow = new List<MenuItem> { CreateMenuItem("") };
            var skipCount = MaxObjectsPerPage * (CurrentPageNumber - 1);

            switch (category)
            {
                case CategoryTypes.Item when action == ActionTypes.Deposit:
                case CategoryTypes.Equipment when action == ActionTypes.Deposit:
                {
                    var itemEquipmentList = party.Items.Where(RomItemWherePredicate(category)).OrderBy(x => x.item.Name).ToList();
                    UpdatePagingLabelsForObjectCount(itemEquipmentList.Count);

                    if (itemEquipmentList.Count == 0)
                    {
                        break;
                    }

                    var itemEquipmentToShow = itemEquipmentList.Skip(skipCount).Take(MaxObjectsPerPage).ToList();
                    menuItemsToShow = itemEquipmentToShow.Select(x => CreateMenuItem(x.item.Name, x.num, x.item.guId)).ToList();
                    break;
                }
                case CategoryTypes.Item when action == ActionTypes.Withdraw:
                case CategoryTypes.Equipment when action == ActionTypes.Withdraw:
                {
                    var itemEquipmentList = category == CategoryTypes.Item
                        ? _bankCache.ItemChunks
                        : _bankCache.EquipmentChunks;

                    UpdatePagingLabelsForObjectCount(itemEquipmentList.Count);

                    if (itemEquipmentList.Count == 0)
                    {
                        break;
                    }

                    var itemEquipmentToShow = itemEquipmentList.Skip(skipCount).Take(MaxObjectsPerPage).ToList();
                    menuItemsToShow = itemEquipmentToShow.Select(x => CreateMenuItem(x.Name, x.Quantity, new Guid(x.GuidString))).ToList();
                    break;
                }
            }

            if (menuItemsToShow.Count == 1 && string.IsNullOrWhiteSpace(menuItemsToShow[0].name))
            {
                BankSystem.Category = CategoryTypes.None;
                CurrentHudState = HudState.CategorySelect;
                CurrentIndex = -1;
                ChangeLayoutTo(CategorySelection);
                return;
            }
            
            _itemEquipmentContainer.subItems = menuItemsToShow;
            ChangeLayoutTo(ItemEquipmentSelection);
            SetupIconsForMenuItems(menuItemsToShow);
        }

        public void UpdateItemEquipmentDetails(string romItemName, string romItemDescription)
        {
            _detailsHeader.text = romItemName;
            _detailsBody.text = romItemDescription;

            _detailsHeader.PropertyChanged?.Invoke();
            _detailsBody.PropertyChanged?.Invoke();
        }

        public void UpdateRestrictionsVisibility(ActionTypes action)
        {
            _restrictionsContainer.drawable = action == ActionTypes.Deposit && HasRestrictions();
            _restrictionsContainer.PropertyChanged?.Invoke();
        }

        public void UpdateRestrictionContent(ActionTypes action, CategoryTypes category, SystemData system)
        {
            if (action == ActionTypes.Withdraw || !HasRestrictions())
            {
                return;
            }
            
            var restrictions = _bankSettings.GetRestrictionsForCategory(category);
            
            _restrictionsContainer.size.Y = restrictions.Count == 2
                ? 202
                : 142;
            
            var restrictionTypes = Enum.GetNames(typeof(RestrictionType));
            _restrictionsContainer.subItems.RemoveAll(x => restrictionTypes.Contains(x.SearchTag));
            _restrictionsContainer.subItems.AddRange(CreateMenuItemsForRestrictions(restrictions, system, category));

            _restrictionsContainer.PropertyChanged?.Invoke();
        }
        
        private bool HasRestrictions() => _bankSettings.IsRestrictingItemQuantity
                                          || _bankSettings.IsRestrictingEquipmentQuantity
                                          || _bankSettings.IsRestrictingWeightCapacity;
        
        private static Func<Party.ItemStack, bool> RomItemWherePredicate(CategoryTypes category) =>
            category == CategoryTypes.Item
                ? (Func<Party.ItemStack, bool>) (x => !x.item.IsWeapon && !x.item.IsArmor)
                : x => x.item.IsWeapon || x.item.IsArmor;

        private void SetupIconsForMenuItems(List<MenuItem> menuItemsToShow)
        {
            DrawableIcons.Clear();

            for (var i = 0; i < menuItemsToShow.Count; i++)
            {
                LayoutDrawer.SetSelectIndex(i);
                var currentMenuItem = LayoutDrawer.GetSelectMenuItem();
                var romItemId = new Guid(_helper.GetTagContents(_helper.GetTag(currentMenuItem.SearchTag, "$itemid")));
                var selectedObject = _catalog.getItemFromGuid<NItem>(romItemId);
                var iconTexture = _catalog.getItemFromGuid(selectedObject.icon.guId) as Texture;
                var iconImgId = Graphics.GetIconImgId(iconTexture);
                iconImgId.getTexture().addRef();

                var posX = _itemEquipmentContainer.pos.X + currentMenuItem.pos.X + _itemEquipmentContainer.offset.X;
                var posYBase = _itemEquipmentContainer.pos.Y + currentMenuItem.pos.Y * 2 + currentMenuItem.subItems[0].pos.Y * currentMenuItem.subItems[0].scale.X +
                               _itemEquipmentContainer.offset.Y;
                var posY = i != 0
                    ? posYBase + (_itemEquipmentContainer.subItemsBaseHeight + _itemEquipmentContainer.subItemMergin.Y) * i
                    : posYBase;
                DrawableIcons.Add(new DrawableIcon(iconTexture, (int)posX, (int)posY, selectedObject.icon.x, selectedObject.icon.y, 255, 255, 255));
            }

            LayoutDrawer.SetSelectIndex(0);
        }

        private void UpdatePagingLabelsForObjectCount(int objectCount)
        {
            MaximumPages = (int)Math.Ceiling((double)objectCount / MaxObjectsPerPage);

            if (objectCount <= MaxObjectsPerPage)
            {
                _pageLabel.text = "";
                _currentPageLabel.text = "";
                _pageSeparator.text = "";
                _maxPageLabel.text = "";
            }
            else
            {
                _pageLabel.text = "Page:";
                _currentPageLabel.text = CurrentPageNumber.ToString();
                _pageSeparator.text = "/";
                _maxPageLabel.text = MaximumPages.ToString();
            }
        }

        private void InitialiseLayoutNodes()
        {
            var allLayoutNodes = _catalog.getLayoutProperties().UserLayoutNodes;
            BankOptions = allLayoutNodes.FirstOrDefault(x => x.SearchTag == "BankOptionsSelection");
            CategorySelection = allLayoutNodes.FirstOrDefault(x => x.SearchTag == "BankCategorySelection");
            ItemEquipmentSelection = allLayoutNodes.FirstOrDefault(x => x.SearchTag == "BankItemEquipmentSelection");
            QuantitySelection = allLayoutNodes.FirstOrDefault(x => x.SearchTag == "BankQuantitySelection");
            NothingOfCategory = allLayoutNodes.FirstOrDefault(x => x.SearchTag == "NothingOfCategory");
        }

        private void InitialiseBankCategoryMenuItems() =>
            _bankCategoryOptions = CategorySelection?.MenuSettings.items.FirstOrDefault(x => x.SearchTag == "$BankCategoryOptions");

        private void InitialiseItemEquipmentMenuItems()
        {
            var nodeParentMenuItems = ItemEquipmentSelection?.MenuSettings.items;
            _itemEquipmentContainer = nodeParentMenuItems?.FirstOrDefault(x => x.SearchTag == "$BankItemEquipmentContainer");
            _itemEquipmentSelectionTitle = nodeParentMenuItems?.FirstOrDefault(x => x.SearchTag == "$BankItemEquipmentTitle");
            _itemEquipmentDetailsContainer = nodeParentMenuItems?.FirstOrDefault(x => x.SearchTag == "$BankDetailsContainer");
            _detailsHeader = _itemEquipmentDetailsContainer?.subItems.FirstOrDefault(x => x.SearchTag == "$BankDetailsHeader");
            _detailsBody = _itemEquipmentDetailsContainer?.subItems.FirstOrDefault(x => x.SearchTag == "$BankDetailsBody");
            _restrictionsContainer = nodeParentMenuItems?.FirstOrDefault(x => x.SearchTag == "$BankRestrictionsContainer");
            _pageLabel = nodeParentMenuItems?.FirstOrDefault(x => x.SearchTag == "$infoPageLabel");
            _currentPageLabel = nodeParentMenuItems?.FirstOrDefault(x => x.SearchTag == "$infoCurrentPageNum");
            _pageSeparator = nodeParentMenuItems?.FirstOrDefault(x => x.SearchTag == "$infoPageSeparator");
            _maxPageLabel = nodeParentMenuItems?.FirstOrDefault(x => x.SearchTag == "$infoMaxPageNum");

            if (_detailsHeader == null || _detailsBody == null)
            {
                _helper.PushLog("Bank System: _detailsHeader and/or _detailsBody is null during plugin initialisation");
                return;
            }
            
            _detailsHeader.text = string.Empty;
            _detailsBody.text = string.Empty;

            _detailsHeader.PropertyChanged?.Invoke();
            _detailsBody.PropertyChanged?.Invoke();
        }

        private void InitialiseQuantityMenuItems()
        {
            _quantityTitleText = QuantitySelection?.MenuSettings.items.FirstOrDefault(x => x.SearchTag == "$BankQuantityTitle");
            
            var containerSubItems = QuantitySelection?.MenuSettings.items.FirstOrDefault(x => x.SearchTag == "$BankQuantityContainer")?.subItems;
            _quantityHelperText = containerSubItems?.FirstOrDefault(x => x.SearchTag == "$QuantityHelperText");
            QuantityString = containerSubItems?.FirstOrDefault(x => x.SearchTag == "$QuantityValue");
        }

        private void InitialiseCurrencyMenuItems()
        {
            _currencyAvailableContainer = QuantitySelection?.MenuSettings.items.FirstOrDefault(x => x.SearchTag == "$CurrencyAvailableContainer");
            _quantityAvailableHeader = _currencyAvailableContainer?.subItems.FirstOrDefault(x => x.SearchTag == "$CurrencyAvailableHeader");
            _quantityAvailable = _currencyAvailableContainer?.subItems.FirstOrDefault(x => x.SearchTag == "$CurrencyAvailable");
        }

        private void InitialiseNothingOfCategoryMenuItems() =>
            _nothingOfCategoryMessage = NothingOfCategory?.MenuSettings.items.FirstOrDefault(x => x.SearchTag == "$NothingOfCategoryContainer")?
                .subItems.FirstOrDefault(x => x.SearchTag == "$NothingOfCategoryMessage");

        private static MenuItem CreateMenuItem(string objectName, int? quantity = null, Guid? romItemId = null)
        {
            var content = objectName;
            if (objectName.Length > 20)
            {
                content = objectName.Substring(0, 20);
                content += "...";
            }

            var subItems = new List<MenuItem>
            {
                new MenuItem
                {
                    layoutType = MenuItem.LayoutType.TEXT_PANEL,
                    itemType = MenuItem.ItemType.CONTAINER,
                    posType = MenuItem.PosType.MANUAL,
                    sizeType = MenuItem.SizeType.MANUAL,
                    name = objectName,
                    text = content,
                    textColor = "#FFFFFFFF",
                    SearchTag = objectName,
                    displayType = MenuItem.DisplayType.TEXT_WITH_ICON,
                    size = new Vector2(268, 40),
                    scale = new Vector2(1),
                    origin = MenuItem.Origin.TopLeft,
                    offset = new Vector2(38, 0),
                    useClipping = false,
                    useMultiLineText = false
                }
            };

            subItems.Insert(0, new MenuItem
            {
                layoutType = MenuItem.LayoutType.TEXT_PANEL,
                itemType = MenuItem.ItemType.CONTAINER,
                posType = MenuItem.PosType.MANUAL,
                sizeType = MenuItem.SizeType.MANUAL,
                name = objectName + " Icon",
                text = "",
                SearchTag = objectName,
                displayType = MenuItem.DisplayType.TEXT_WITH_ICON,
                size = new Vector2(32, 32),
                scale = new Vector2(1),
                origin = MenuItem.Origin.TopLeft,
                offset = new Vector2(0, 0),
                useClipping = false
            });

            subItems.Add(new MenuItem
            {
                layoutType = MenuItem.LayoutType.TEXT_PANEL,
                itemType = MenuItem.ItemType.CONTAINER,
                posType = MenuItem.PosType.MANUAL,
                sizeType = MenuItem.SizeType.MANUAL,
                name = objectName + " Quantity",
                text = $"x{quantity?.ToString() ?? ""}",
                SearchTag = objectName,
                displayType = MenuItem.DisplayType.TEXT_WITH_ICON,
                size = new Vector2(80, 40),
                scale = new Vector2(1),
                origin = MenuItem.Origin.TopLeft,
                offset = new Vector2(310, 0),
                useClipping = false,
                clippingWithParent = false,
                useMultiLineText = false
            });

            return new MenuItem
            {
                layoutType = MenuItem.LayoutType.MENU_SUB_CONTAINER,
                itemType = MenuItem.ItemType.CONTAINER,
                posType = MenuItem.PosType.MANUAL,
                sizeType = MenuItem.SizeType.MANUAL,
                name = objectName,
                displayType = MenuItem.DisplayType.TEXT_WITH_ICON,
                SearchTag = $"$ItemId({romItemId})",
                subItems = subItems,
                clippingWithParent = true
            };
        }

        private List<MenuItem> CreateMenuItemsForRestrictions(List<Restriction> restrictions, SystemData system, CategoryTypes category)
        {
            var menuItems = new List<MenuItem>();

            for (var i = 0; i < restrictions.Count; i++)
            {
                var restrictionTypeName = restrictions[i].Type.ToString();
                var restrictionValue = _bankCache.GetDepositedAmountAndLimit(restrictions[i], category, system);
                var restrictionSpaces = new string(' ', restrictions[i].Type == RestrictionType.Quantity ? 10 : 13);
                var content = $"{restrictionTypeName}{restrictionSpaces}{restrictionValue.Item1} / {restrictionValue.Item2}";

                var offset = i == 0
                    ? new Vector2(27, 73)
                    : new Vector2(27, 131);
                
                var capacityUsagePercent = (double) restrictionValue.Item1 / restrictionValue.Item2 * 100;
                var textColor = "#FFFFFFFF";

                if (capacityUsagePercent >= 70 && capacityUsagePercent < 90)
                {
                    textColor = "#FFBF00FF";
                }
                else if (capacityUsagePercent >= 90)
                {
                    textColor = "#FF4D4DFF";
                }
                
                menuItems.Add(new MenuItem
                {
                    layoutType = MenuItem.LayoutType.TEXT_PANEL,
                    itemType = MenuItem.ItemType.CONTAINER,
                    posType = MenuItem.PosType.MANUAL,
                    sizeType = MenuItem.SizeType.MANUAL,
                    name = restrictionTypeName,
                    text = content,
                    textColor = textColor,
                    SearchTag = restrictionTypeName,
                    displayType = MenuItem.DisplayType.TEXT_WITH_ICON,
                    size = new Vector2(336, 41),
                    scale = new Vector2(1),
                    origin = MenuItem.Origin.TopLeft,
                    offset = offset,
                    useClipping = false,
                    useMultiLineText = false
                });
            }
            
            return menuItems;
        }

        public enum HudState
        {
            None,
            OptionSelect,
            CategorySelect,
            ItemEquipmentSelect,
            QuantitySelect,
            Error
        }

    }

    public class DrawableIcon
    {
        public readonly Texture IconTex;
        public readonly int PosX;
        public readonly int PosY;
        public readonly int IconX;
        public readonly int IconY;
        public readonly byte R;
        public readonly byte G;
        public readonly byte B;

        public DrawableIcon(Texture tex, int posX, int posY, int iconX, int iconY, byte r, byte g, byte b)
        {
            IconTex = tex;
            PosX = posX;
            PosY = posY;
            IconX = iconX;
            IconY = iconY;
            R = r;
            G = g;
            B = b;
        }
    }
}