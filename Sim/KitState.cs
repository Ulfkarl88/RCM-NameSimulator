using TaleWorlds.Core;

namespace RcmSim
{
    /// <summary>Un hueco del conjunto (casco, cuerpo...): la pieza y si se lleva puesta.</summary>
    public class KitSlot
    {
        public string Title { get; init; }
        public bool Worn { get; set; } = true;
        public ItemInput Item { get; set; }
    }

    /// <summary>Conjunto completo del "Body map", compartido entre pestañas.</summary>
    public class KitState
    {
        public string Tab { get; set; } = "name";

        public KitSlot Head { get; } = new() { Title = "Helmet", Item = new ItemInput
            { Id = "kit_helmet", Name = "Nasal Helmet with Mail Aventail", Type = ItemObject.ItemTypeEnum.HeadArmor,
              Material = ArmorComponent.ArmorMaterialTypes.Plate, HeadArmor = 35 } };
        public KitSlot Body { get; } = new() { Title = "Body", Item = new ItemInput
            { Id = "kit_body", Name = "Lamellar Vest over Mail Hauberk", Type = ItemObject.ItemTypeEnum.BodyArmor,
              Material = ArmorComponent.ArmorMaterialTypes.Plate, BodyArmor = 42, ArmArmor = 6, LegArmor = 10 } };
        public KitSlot Hands { get; } = new() { Title = "Gloves", Worn = false, Item = new ItemInput
            { Id = "kit_gloves", Name = "Leather Gloves", Type = ItemObject.ItemTypeEnum.HandArmor,
              Material = ArmorComponent.ArmorMaterialTypes.Leather, ArmArmor = 6, CoversHands = true } };
        public KitSlot Legs { get; } = new() { Title = "Legs", Item = new ItemInput
            { Id = "kit_boots", Name = "Leather Boots", Type = ItemObject.ItemTypeEnum.LegArmor,
              Material = ArmorComponent.ArmorMaterialTypes.Leather, LegArmor = 8 } };
        public KitSlot Cape { get; } = new() { Title = "Cape / shoulders", Item = new ItemInput
            { Id = "kit_pauldrons", Name = "Plate Pauldrons", Type = ItemObject.ItemTypeEnum.Cape,
              Material = ArmorComponent.ArmorMaterialTypes.Plate, BodyArmor = 8, ArmArmor = 6 } };

        public IEnumerable<KitSlot> Slots => new[] { Head, Body, Hands, Legs, Cape };

        public KitSlot SlotFor(ItemObject.ItemTypeEnum t) => t switch
        {
            ItemObject.ItemTypeEnum.HeadArmor => Head,
            ItemObject.ItemTypeEnum.BodyArmor => Body,
            ItemObject.ItemTypeEnum.HandArmor => Hands,
            ItemObject.ItemTypeEnum.LegArmor => Legs,
            ItemObject.ItemTypeEnum.Cape => Cape,
            _ => null
        };

        public RCM.MaterialClassifier.AgentArmorSet BuildSet()
        {
            RCM.ArmorProfile P(KitSlot s) => s.Worn ? Simulator.Classify(s.Item) : default;
            return new RCM.MaterialClassifier.AgentArmorSet
            {
                Head = P(Head), Body = P(Body), Hands = P(Hands), Legs = P(Legs), Cape = P(Cape), IsValid = true
            };
        }

        public event Action Changed;
        public void NotifyChanged() => Changed?.Invoke();
    }
}
