using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.View;
using EquipmentType = TaleWorlds.Core.Equipment.EquipmentType;

namespace LoadoutSets;

/// <summary>
/// The changes of set under way in a battle. Each takes some time, during which the character does not
/// attack, and a wound may interrupt it.
/// </summary>
internal sealed class BattleOrders
{
    // How long to wait after that for the character to finish a jump, a reload or the like.
    private const float MaxWaitSeconds = 3f;

    private readonly LoadoutRegistry _registry;
    private readonly BattleGear _gear = new BattleGear();
    private readonly List<Order> _orders = new List<Order>();

    public BattleOrders(LoadoutRegistry registry)
    {
        _registry = registry;
    }

    /// <summary>Someone has just put on another set.</summary>
    public event Action Dressed;

    /// <summary>One bar per order.</summary>
    public MBBindingList<LoadoutChangeVM> Bars { get; } = new MBBindingList<LoadoutChangeVM>();

    public void Start(LoadoutTarget target, int index, IReadOnlyDictionary<Hero, Agent> agents)
    {
        // The wheel may have been open for a while, so some may have fallen or be changing to that set already.
        List<Hero> heroes = target.GetHeroesToSwitch(index).Where(hero => agents.TryGetValue(hero, out Agent agent) && agent.IsActive()
            && !_orders.Any(order => order.Index == index && order.Members.Any(member => member.Hero == hero))).ToList();
        if (heroes.Count == 0)
        {
            return;
        }

        // The last order counts.
        foreach (Order order in _orders.ToList())
        {
            foreach (Member member in order.Members.Where(member => heroes.Contains(member.Hero)).ToList())
            {
                Leave(order, member);
            }
        }

        var started = new Order(target.Outfit, index, target.GetSetName(heroes, index), LoadoutSettings.ChangeSeconds);
        started.Members.AddRange(heroes.Select(hero => new Member(hero, agents[hero])));
        started.Bar = new LoadoutChangeVM(GetText(heroes, started.SetName).ToString());
        started.Members.ForEach(HoldAttack);
        _orders.Add(started);
        if (started.Duration > 0f)
        {
            Bars.Add(started.Bar);
        }
    }

    public void OnHurt(Agent agent)
    {
        if (!LoadoutSettings.DoWoundsInterrupt)
        {
            return;
        }

        // Only noted: the game is still resolving the blow.
        foreach (Order order in _orders)
        {
            foreach (Member member in order.Members)
            {
                member.IsHurt |= member.Agent == agent;
            }
        }
    }

    public void Tick(float dt)
    {
        if (_orders.Count == 0)
        {
            return;
        }

        // Dressing a character is heavy work for one frame, so they take turns.
        bool canDress = true;
        foreach (Order order in _orders.ToList())
        {
            order.Seconds += dt;
            order.Bar.Progress = order.Seconds < order.Duration ? (int)(order.Seconds / order.Duration * 100f) : 100;
            foreach (Member member in order.Members.ToList())
            {
                if (!member.Agent.IsActive())
                {
                    Leave(order, member);
                }
                else if (IsInterrupted(member))
                {
                    Interrupt(order, member);
                }
                else if (order.Seconds >= order.Duration && canDress)
                {
                    if (!IsBusy(member.Agent))
                    {
                        canDress = false;
                        Dress(order, member);
                    }
                    else if (order.Seconds > order.Duration + MaxWaitSeconds)
                    {
                        Interrupt(order, member);
                    }
                }
            }
        }
    }

    public void CancelAll()
    {
        foreach (Order order in _orders.ToList())
        {
            foreach (Member member in order.Members.ToList())
            {
                Leave(order, member);
            }
        }
    }

    private void Dress(Order order, Member member)
    {
        // The mission itself may have changed their clothes meanwhile, as some hideouts do.
        if (BattleGear.GetWornOutfit(member.Hero, member.Agent) != order.Outfit)
        {
            Interrupt(order, member);
            return;
        }

        _gear.SwitchTo(member.Agent, _registry.Get(member.Hero, order.Outfit), Outfits.GetGear(member.Hero, order.Outfit), order.Index);
        PartyBase.MainParty.MemberRoster.UpdateVersion();
        PartyBase.MainParty.SetVisualAsDirty();
        order.Switched.Add(member.Hero);
        Dressed?.Invoke();
        Leave(order, member);
    }

    private void Interrupt(Order order, Member member)
    {
        if (member.Hero == Hero.MainHero)
        {
            MBInformationManager.AddQuickInformation(new TextObject("{=LSetInterrupted}Set change interrupted."));
        }
        else
        {
            // In the corner: there may be several at once, and those in the centre are shown one after another.
            InformationManager.DisplayMessage(new InformationMessage(new TextObject("{=LSetInterruptedOther}{HERO}: set change interrupted.")
                .SetTextVariable("HERO", member.Hero.Name).ToString()));
        }

        Leave(order, member);
    }

    /// <summary>The character is done with the order, one way or another. With the last one, so is the order.</summary>
    private void Leave(Order order, Member member)
    {
        order.Members.Remove(member);
        ResumeAttack(member);
        if (order.Members.Count > 0)
        {
            return;
        }

        _orders.Remove(order);
        Bars.Remove(order.Bar);
        order.Bar.OnFinalize();
        if (order.Switched.Count > 0)
        {
            UISoundsHelper.PlayUISound(UISoundsHelper.DefaultSounds.TransferSound);
            MBInformationManager.AddQuickInformation(LoadoutTexts.GetSwitchedMessage(order.Switched, order.Outfit,
                order.Switched.Count == 1 ? LoadoutTexts.GetSetName(_registry.Get(order.Switched[0], order.Outfit), order.Index) : order.SetName));
        }
    }

    private static TextObject GetText(List<Hero> heroes, string setName)
    {
        TextObject text;
        if (heroes.Count > 1)
        {
            text = new TextObject("{=LSetChangingMany}{COUNT} heroes: changing to set {SET}").SetTextVariable("COUNT", heroes.Count);
        }
        else if (heroes[0] != Hero.MainHero)
        {
            text = new TextObject("{=LSetChangingOther}{HERO}: changing to set {SET}").SetTextVariable("HERO", heroes[0].Name);
        }
        else
        {
            text = new TextObject("{=LSetChanging}Changing to set {SET}");
        }

        return text.SetTextVariable("SET", setName);
    }

    private static bool IsInterrupted(Member member)
    {
        Agent agent = member.Agent;
        if (member.IsHurt || agent.IsUsingGameObject || agent.IsInWater() || !agent.Equipment[EquipmentIndex.ExtraWeaponSlot].IsEmpty)
        {
            return true;
        }

        // The player chooses between fighting and changing. The others have been told not to attack, and may still defend themselves.
        const Agent.MovementControlFlag fighting = Agent.MovementControlFlag.AttackMask
            | Agent.MovementControlFlag.DefendMask | Agent.MovementControlFlag.DefendBlock;
        return agent.IsPlayerControlled && (agent.MovementFlags & fighting) != 0;
    }

    /// <summary>Whether the character is in the middle of a movement that involves the weapons or the whole body.</summary>
    private static bool IsBusy(Agent agent)
    {
        for (int channel = 0; channel <= 1; channel++)
        {
            Agent.ActionCodeType action = agent.GetCurrentActionType(channel);
            if ((action >= Agent.ActionCodeType.DefendFist && action <= Agent.ActionCodeType.SwitchAlternative)
                || (action >= Agent.ActionCodeType.Mount && action <= Agent.ActionCodeType.Dash)
                || (action >= Agent.ActionCodeType.LadderRaise && action <= Agent.ActionCodeType.MountStrike))
            {
                return true;
            }
        }

        return false;
    }

    private static void HoldAttack(Member member)
    {
        Agent agent = member.Agent;
        if (!agent.IsAIControlled)
        {
            return;
        }

        // Some missions hold their attack already, and then it is not for us to give it back.
        Agent.AIScriptedFrameFlags flags = agent.GetScriptedFlags();
        member.IsHeld = true;
        member.WasHeldBefore = (flags & Agent.AIScriptedFrameFlags.NoAttack) != 0;
        agent.SetScriptedFlags(flags | Agent.AIScriptedFrameFlags.NoAttack);
        agent.SetFiringOrder(FiringOrder.RangedWeaponUsageOrderEnum.HoldYourFire);
    }

    private static void ResumeAttack(Member member)
    {
        Agent agent = member.Agent;
        if (!member.IsHeld || !agent.IsActive())
        {
            return;
        }

        if (!member.WasHeldBefore)
        {
            agent.SetScriptedFlags(agent.GetScriptedFlags() & ~Agent.AIScriptedFrameFlags.NoAttack);
        }

        agent.SetFiringOrder(agent.Formation?.FiringOrder.OrderEnum ?? FiringOrder.RangedWeaponUsageOrderEnum.FireAtWill);
    }

    private sealed class Order
    {
        public Order(EquipmentType outfit, int index, string setName, float duration)
        {
            Outfit = outfit;
            Index = index;
            SetName = setName;
            Duration = duration;
        }

        public EquipmentType Outfit { get; }

        public int Index { get; }

        public string SetName { get; }

        /// <summary>In seconds. Kept from the start, in case the setting is changed meanwhile.</summary>
        public float Duration { get; }

        public LoadoutChangeVM Bar { get; set; }

        public float Seconds { get; set; }

        /// <summary>Those still changing.</summary>
        public List<Member> Members { get; } = new List<Member>();

        public List<Hero> Switched { get; } = new List<Hero>();
    }

    private sealed class Member
    {
        public Member(Hero hero, Agent agent)
        {
            Hero = hero;
            Agent = agent;
        }

        public Hero Hero { get; }

        public Agent Agent { get; }

        public bool IsHurt { get; set; }

        public bool IsHeld { get; set; }

        public bool WasHeldBefore { get; set; }
    }
}
