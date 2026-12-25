using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Suits;

public sealed class CodexTransformation : TransformationSet
{
	public const string ID = "BookWorm";

	private static readonly ModelId[] Volumes =
	[
		ModelDb.GetId<Necronomicon>(),
		ModelDb.GetId<BookOfBelial>(),
		ModelDb.GetId<TheBible>(),
		ModelDb.GetId<BookOfShadows>(),
		ModelDb.GetId<BookOfRevelations>(),
		ModelDb.GetId<AnarchistCookbook>(),
		ModelDb.GetId<SatanicBible>()
	];

	public override string SuitId => ID;

	protected override IEnumerable<ModelId> SuitComponents => Volumes;
}
