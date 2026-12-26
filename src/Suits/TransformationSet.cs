using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Suits;

public abstract class TransformationSet
{
	private readonly HashSet<ModelId> _collectedPieces = [];

	public abstract string SuitId { get; }

	public abstract string BannerText { get; }

	public abstract string LocKeyPrefix { get; }

	public abstract string IconPath { get; }

	public bool Activated { get; private set; }

	public int CollectedCount => _collectedPieces.Count;

	public virtual int Threshold => 3;

	public IReadOnlyCollection<ModelId> Components => SuitComponentsList;

	public IEnumerable<ModelId> CollectedPieces => _collectedPieces;

	protected abstract IEnumerable<ModelId> SuitComponents { get; }

	private IReadOnlyCollection<ModelId> SuitComponentsList =>
		SuitComponents as IReadOnlyCollection<ModelId> ?? SuitComponents.ToArray();

	public bool ContainsPiece(ModelId pieceId) => SuitComponents.Contains(pieceId);

	public bool TryRecordPiece(ModelId pieceId)
	{
		if (!SuitComponents.Contains(pieceId))
		{
			return false;
		}

		bool wasActivated = Activated;
		_collectedPieces.Add(pieceId);
		if (_collectedPieces.Count >= Threshold)
		{
			Activated = true;
		}

		return !wasActivated && Activated;
	}

	public void RestorePiece(ModelId pieceId)
	{
		if (!SuitComponents.Contains(pieceId))
		{
			return;
		}

		_collectedPieces.Add(pieceId);
		if (_collectedPieces.Count >= Threshold)
		{
			Activated = true;
		}
	}
}
