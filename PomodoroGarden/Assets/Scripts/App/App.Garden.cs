using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PomodoroGarden
{
    /// <summary>The Garden tab: the islands your sessions have filled, and the plants you can grow.</summary>
    public partial class App
    {
        class Card
        {
            public Species Species;
            public Image Box;
            public PlantGraphic Plant;
            public TextMeshProUGUI Info;
            public Button Action;
        }

        class GardenChip
        {
            public Garden Garden;
            public Image Edge;
            public IslandGraphic Picture;
            public TextMeshProUGUI Name;
            public IconGraphic Lock;
        }

        const int PlantColumns = 3;

        Card[] _cards;
        GardenChip[] _chips;
        RectTransform _islandsPage, _plantsPage;
        Button _islandsTab, _plantsTab, _plantHere, _older, _newer;
        IslandGraphic _island;
        TextMeshProUGUI _gardenName, _gardenInfo;
        string _viewed; // the garden on show, which may not be the one being planted in
        int _islandIndex;

        void BuildGarden(RectTransform root)
        {
            Ui.Label(root, "Title", "Garden", 60, Palette.Text, TextAlignmentOptions.Left, true).rectTransform.At(0, 1, 60, -30, 400, 80);
            var tabs = Ui.Box(root, "Views", Palette.Glass);
            tabs.rectTransform.At(1, 1, -50, -30, 480, 100);
            _islandsTab = Ui.Button(tabs.transform, "IslandsTab", "Islands", 34, Color.clear, Palette.Text, () => ShowPlants(false));
            ((RectTransform)_islandsTab.transform).At(0, .5f, 6, 0, 232, 88);
            _plantsTab = Ui.Button(tabs.transform, "PlantsTab", "Plants", 34, Color.clear, Palette.Text, () => ShowPlants(true));
            ((RectTransform)_plantsTab.transform).At(1, .5f, -6, 0, 232, 88);

            _islandsPage = Ui.Rect(root, "Islands").Fill(0, 0, 0, 160);
            _plantsPage = Ui.Rect(root, "Plants").Fill(0, 0, 0, 160);
            BuildIslands(_islandsPage);
            BuildPlants(_plantsPage);
            ViewGarden(Model.Data.currentGarden);
            ShowPlants(false);
        }

        void BuildIslands(RectTransform page)
        {
            _island = Ui.Vector<IslandGraphic>(page, "Island");
            _island.Animated = false;
            _older = Ui.Button(page, "OlderIsland", "", 40, Palette.GlassStrong, Palette.Text, () => { _islandIndex--; RefreshGarden(); });
            Ui.Icon(_older.transform, Icon.Left, Palette.Text).rectTransform.At(.5f, .5f, 0, 0, 44, 44);
            _newer = Ui.Button(page, "NewerIsland", "", 40, Palette.GlassStrong, Palette.Text, () => { _islandIndex++; RefreshGarden(); });
            Ui.Icon(_newer.transform, Icon.Right, Palette.Text).rectTransform.At(.5f, .5f, 0, 0, 44, 44);

            Ui.Glass(page, "NameCard").rectTransform.At(.5f, 0, 0, 398, 700, 146);
            _gardenName = Ui.Label(page, "GardenName", "", 54, Palette.Text, TextAlignmentOptions.Center, true);
            _gardenName.rectTransform.At(.5f, 0, 0, 462, 700, 70);
            _gardenInfo = Ui.Label(page, "GardenInfo", "", 34, Palette.Muted);
            _gardenInfo.rectTransform.At(.5f, 0, 0, 412, 680, 50);

            _chips = new GardenChip[Garden.All.Length];
            const float w = 188, gap = 12;
            for (var i = 0; i < _chips.Length; i++)
            {
                var garden = Garden.All[i];
                var box = Ui.Box(page, garden.Id + "Chip", Palette.Glass, true);
                box.rectTransform.At(.5f, 0, (i - (_chips.Length - 1) / 2f) * (w + gap), 194, w, 190);
                var button = box.gameObject.AddComponent<Button>();
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => { ViewGarden(garden.Id); RefreshGarden(); });
                var chip = _chips[i] = new GardenChip { Garden = garden, Edge = Ui.Edge(box.transform, Palette.Hairline) };
                chip.Picture = Ui.Vector<IslandGraphic>(box.transform, "Picture");
                chip.Picture.Animated = false;
                chip.Picture.Headroom = false;
                chip.Picture.rectTransform.At(.5f, 1, 0, -20, 150, 104);
                chip.Lock = Ui.Icon(box.transform, Icon.Lock, Palette.Text);
                chip.Lock.rectTransform.At(.5f, 1, 0, -44, 40, 40);
                chip.Name = Ui.Label(box.transform, "Name", garden.Name, 28, Palette.Text);
                chip.Name.rectTransform.At(.5f, 0, 0, 14, 184, 40);
            }

            _plantHere = Ui.Button(page, "PlantHere", "", 44, Palette.Accent, Palette.OnAccent, () =>
            {
                if (!Model.SelectGarden(_viewed)) return;
                Save();
                RefreshAll();
                Toast($"New plants will go in {Garden.Get(_viewed).Name}.");
            });
            ((RectTransform)_plantHere.transform).At(.5f, 0, 0, 34, 988, 130);
        }

        void BuildPlants(RectTransform page)
        {
            _cards = new Card[Species.All.Length];
            for (var i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i] = new Card { Species = Species.All[i] };
                card.Box = Ui.Glass(page, card.Species.Name);
                card.Plant = Ui.Vector<PlantGraphic>(card.Box.transform, "Plant");
                card.Plant.rectTransform.Fill(16, 186, 16, 16);
                card.Plant.Animated = false;
                var name = Ui.Label(card.Box.transform, "Name", card.Species.Name, 34, Palette.Text, TextAlignmentOptions.Center, true);
                name.rectTransform.At(.5f, 0, 0, 140, 300, 46);
                card.Info = Ui.Label(card.Box.transform, "Info", "", 27, Palette.Muted);
                card.Info.rectTransform.At(.5f, 0, 0, 104, 304, 38);
                card.Action = Ui.Button(card.Box.transform, "Action", "", 29, Palette.GlassStrong, Palette.Text, () => OnCard(card));
                ((RectTransform)card.Action.transform).At(.5f, 0, 0, 14, 284, 84);
            }
        }

        void LayoutGarden()
        {
            var height = _islandsPage.rect.height;
            _island.rectTransform.At(.5f, 1, 0, 0, Mathf.Min(_islandsPage.rect.width - 40, 1200), height - 550);
            ((RectTransform)_older.transform).At(.5f, 0, -440, 423, 96, 96);
            ((RectTransform)_newer.transform).At(.5f, 0, 440, 423, 96, 96);

            const float gap = 20, side = 46;
            var rows = (_cards.Length + PlantColumns - 1) / PlantColumns;
            var h = Mathf.Min(580, (height - 20 - gap * (rows - 1)) / rows);
            var w = (Mathf.Min(_plantsPage.rect.width, 1300) - side * 2 - gap * (PlantColumns - 1)) / PlantColumns;
            for (var i = 0; i < _cards.Length; i++)
                _cards[i].Box.rectTransform.At(.5f, 1, (i % PlantColumns - (PlantColumns - 1) / 2f) * (w + gap), -(i / PlantColumns) * (h + gap), w, h);
        }

        void ShowPlants(bool plants)
        {
            _islandsPage.gameObject.SetActive(!plants);
            _plantsPage.gameObject.SetActive(plants);
            _islandsTab.SetColors(plants ? Color.clear : Palette.Mint, plants ? Palette.Muted : Palette.OnAccent);
            _plantsTab.SetColors(plants ? Palette.Mint : Color.clear, plants ? Palette.OnAccent : Palette.Muted);
            RefreshScene();
        }

        void ViewGarden(string id)
        {
            _viewed = id;
            _islandIndex = Model.Islands(id) - 1;
        }

        void OnCard(Card card)
        {
            var s = card.Species;
            if (!Model.Plant(s.Id).unlocked)
                WatchAd(() =>
                {
                    if (Model.UnlockAdWatched(s.Id)) Toast($"{s.Name} unlocked!");
                });
            else if (Model.IsThirsty(s.Id))
                WatchAd(() => { Model.ReviveAdWatched(s.Id); Toast($"{s.Name} watered."); });
            else if (Model.Select(s.Id)) { Save(); ShowScreen(0); }
            else Toast("Finish or give up this session before changing plants.");
        }

        void RefreshGarden()
        {
            RefreshIslands();
            RefreshPlants();
            RefreshScene();
        }

        void RefreshIslands()
        {
            var garden = Garden.Get(_viewed);
            var open = Model.GardenUnlocked(_viewed);
            var islands = Model.Islands(_viewed);
            _islandIndex = Mathf.Clamp(_islandIndex, 0, islands - 1);
            _island.Show(_viewed, Model.Island(_viewed, _islandIndex), !open);
            _older.gameObject.SetActive(_islandIndex > 0);
            _newer.gameObject.SetActive(_islandIndex < islands - 1);

            var count = Model.PlantedIn(_viewed);
            var current = Model.Data.currentGarden == _viewed;
            _gardenName.text = garden.Name;
            _gardenInfo.text = !open ? $"Opens after {Duration(garden.MinutesToUnlock)} of focus"
                : count == 0 ? garden.Blurb
                : $"{count} {(count == 1 ? "plant" : "plants")}" + (islands > 1 ? $", island {_islandIndex + 1} of {islands}" : "");
            _plantHere.interactable = open && !current;
            _plantHere.SetText(!open ? $"{Duration(garden.MinutesToUnlock - Model.TotalMinutes)} of focus to go" : current ? "Planting here" : "Plant here");
            _plantHere.SetColors(open && !current ? Palette.Accent : Palette.GlassStrong, open && !current ? Palette.OnAccent : Palette.Text);

            foreach (var c in _chips)
            {
                var unlocked = Model.GardenUnlocked(c.Garden.Id);
                var viewed = c.Garden.Id == _viewed;
                c.Picture.Show(c.Garden.Id, new PlantedTree[0], !unlocked);
                c.Lock.gameObject.SetActive(!unlocked);
                c.Edge.color = viewed ? Palette.Mint : Palette.Hairline;
                c.Name.color = viewed ? Palette.Text : Palette.Muted;
            }
        }

        void RefreshPlants()
        {
            foreach (var c in _cards)
            {
                var s = c.Species;
                var p = Model.Plant(s.Id);
                var current = Model.Data.currentPlant == s.Id;
                var thirsty = Model.IsThirsty(s.Id);
                var growth = Model.Growth(s.Id);
                c.Plant.Silhouette = !p.unlocked;
                c.Plant.Theme = Model.Data.currentGarden;
                c.Plant.Set(s.Id, p.unlocked ? growth : 1f, WiltOf(s.Id));
                c.Plant.SnapToTarget();
                c.Action.interactable = !(current && !thirsty);
                if (!p.unlocked)
                {
                    var left = s.AdsToUnlock - p.adsWatched;
                    c.Info.text = left == 1 ? "1 ad to unlock" : $"{left} ads to unlock";
                    c.Action.SetText(s.AdsToUnlock == 1 ? "Watch ad" : $"Watch ad ({p.adsWatched}/{s.AdsToUnlock})");
                    c.Action.SetColors(Palette.Accent, Palette.OnAccent);
                }
                else
                {
                    c.Info.text = thirsty ? "Thirsty" : growth >= 1f ? "Full bloom" : $"{GardenModel.StageName(growth)}, {Mathf.FloorToInt(growth * 100)}%";
                    c.Action.SetText(thirsty ? "Ad to water" : current ? "Growing now" : "Grow this");
                    c.Action.SetColors(thirsty ? Palette.Water : Palette.GlassStrong, thirsty ? Palette.OnAccent : Palette.Text);
                }
                c.Info.color = thirsty ? Palette.Warning : Palette.Muted;
            }
        }
    }
}
