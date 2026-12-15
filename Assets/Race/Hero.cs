namespace Starfall
{
    // Immutable loadouts shared by the picker, simulation and presentation.
    // Only the map and objective splits cross the weekly API boundary.
    public sealed class Hero
    {
        public readonly string name, model, color, attack, attackCue, skill, skillCue, description, prism;
        public readonly float interval, duration, cooldown;
        public const float NovaRadius=5.5f, SweepRadius=3.4f, SweepDegrees=160;

        Hero(string name, string color, string attack, string attackCue, float interval,
            string skill, string skillCue, float duration, float cooldown, string description, string prism)
        {
            this.name=name;
            model=name.ToLowerInvariant();
            this.color=color;
            this.attack=attack;
            this.attackCue=attackCue;
            this.interval=interval;
            this.skill=skill;
            this.skillCue=skillCue;
            this.duration=duration;
            this.cooldown=cooldown;
            this.description=description;
            this.prism=prism;
        }

        public static readonly Hero Mage = new Hero("Mage","86E7EB","Moonbolt","bolt",.265f,
            "Nova","nova",.52f,6,"Blast nearby foes and clear shots.","Bolts pierce enemies");
        public static readonly Hero Warrior = new Hero("Warrior","FFA387","Cleave","cleave",.48f,
            "Aegis","ward",1.6f,6,"Block all damage for 1.6 seconds.","Cleave in a full circle");
        public static readonly Hero Archer = new Hero("Archer","D2E990","Quickshot","arrow",.23f,
            "Volley","volley",.55f,6,"Fan out seven piercing arrows.","Arrows pierce enemies");

        public static readonly Hero[] All = { Mage, Warrior, Archer };

        public string BestKey(string rules, string hash)
        {
            // Retain times recorded by the original single-mage client.
            return "best."+rules+"."+hash+(this==Mage ? "" : "."+model);
        }
    }
}
