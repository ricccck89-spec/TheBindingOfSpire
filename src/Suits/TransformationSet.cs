using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Suits;

public abstract class TransformationSet
{
	private readonly HashSet<ModelId> _collectedPieces = [];

	public abstract string SuitId { get; }

	public bool Activated { get; private set; }

	protected abstract IEnumerable<ModelId> SuitComponents { get; }

	protected virtual int Threshold => 3;

	public bool TryRecordPiece(ModelId pieceId)
	{
		if (Activated || !SuitComponents.Contains(pieceId))
		{
			return false;
		}

		if (!_collectedPieces.Add(pieceId) || _collectedPieces.Count < Threshold)
		{
			return false;
		}

		Activated = true;
		return true;
	}
}
