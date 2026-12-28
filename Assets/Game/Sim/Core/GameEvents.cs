using System.Collections.Generic;

namespace ZombieDefense.Sim
{
    public enum EventType
    {
        ShotFired, ProjectileLanded, ZombieHit, ZombieDied, CoinDropped, ZombieAttack,
        CampDamaged, CampDestroyed, StructureDamaged, StructureDestroyed, StructuresChanged,
        ResourceGathered, ResourceDelivered, StorageFull, NodeDepleted, NoToolAvailable, NoPath,
        ToolCrafted, HeroDown, HeroRecovered, SurvivorFound, SurvivorWaiting, HeroJoined,
        PhaseChanged, LevelUp, FireLit, FireMissing, DinnerServed, DinnerMissing, NewDirectionWarning,
        CampUpgraded, WeaponUpgraded, ItemUnlocked
    }

    /// <summary>Kurallardan görüntüye giden tek yönlü bildirim. A ve B'nin anlamı türe göre değişir.</summary>
    public struct GameEvent
    {
        public EventType Type;
        public int A, B;
        public float Amount;
        public Vec2 From, To;
    }

    public sealed class EventQueue
    {
        private readonly List<GameEvent> _items = new List<GameEvent>(1024);
        public int Count => _items.Count;
        public GameEvent this[int i] => _items[i];

        public void Add(EventType type, int a = 0, int b = 0, float amount = 0, Vec2 from = default, Vec2 to = default)
            => _items.Add(new GameEvent { Type = type, A = a, B = b, Amount = amount, From = from, To = to });

        /// <summary>Görüntü olayları okuduktan sonra çağırır. Kapasite korunur, bellek ayrılmaz.</summary>
        public void Clear() => _items.Clear();
    }
}
