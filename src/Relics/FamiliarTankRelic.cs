using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using BindingOfTheSpire.Pets;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// Unified base class for Osty-style defensive tanking familiars.
/// Merges all owned tanking relics into ONE clean TankFamiliarPet guard bar on the field (never overlapping HP bars!),
/// while each familiar relic still orbits smoothly around the player via CharacterCostumeOverlay.
/// </summary>
public abstract class FamiliarTankRelic : RelicModel
{
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public abstract string PetTitleKey { get; }
	public abstract string EmbeddedTextureFile { get; }
	public virtual int PetHp => 20;
	public virtual int PetCount => 1;
	public virtual int TurnAttackDamage => 0;
	public virtual bool TurnAttackUnblockable => false;
	public virtual int ThornsAmount => 0;
	public virtual int DeathAoeDamage => 0;

	public override async Task BeforeCombatStart()
	{
		if (base.Owner?.Creature?.CombatState == null)
		{
			return;
		}

		int totalHp = PetHp * PetCount;
		Creature? existingCreature = base.Owner.Creature.Pets.FirstOrDefault(p => p.IsAlive && p.Monster is TankFamiliarPet);
		if (existingCreature?.Monster is TankFamiliarPet existingPet)
		{
			existingPet.MergeStats(totalHp, ThornsAmount, TurnAttackDamage, TurnAttackUnblockable, DeathAoeDamage);
			if (totalHp > 0)
			{
				await CreatureCmd.GainMaxHp(existingCreature, totalHp);
			}
			if (ThornsAmount > 0)
			{
				await PowerCmd.Apply<ThornsPower>(new ThrowingPlayerChoiceContext(), existingCreature, ThornsAmount, existingCreature, null);
			}
			return;
		}

		var pet = (TankFamiliarPet)ModelDb.Monster<TankFamiliarPet>().ToMutable();
		pet.DisplayName = PetTitleKey;
		pet.EmbeddedTextureFile = EmbeddedTextureFile;
		pet.HpAmount = totalHp;
		pet.TurnAttackDamage = TurnAttackDamage;
		pet.TurnAttackUnblockable = TurnAttackUnblockable;
		pet.ThornsAmount = ThornsAmount;
		pet.DeathAoeDamage = DeathAoeDamage;
		pet.RunRng = base.Owner.RunState.Rng;

		Creature petCreature = base.Owner.Creature.CombatState.CreateCreature(pet, CombatSide.Player, null);
		petCreature.SetMaxHpInternal(totalHp);
		petCreature.SetCurrentHpInternal(totalHp);

		await PlayerCmd.AddPet(petCreature, base.Owner);
		await pet.AfterAddedToRoom();
	}
}
