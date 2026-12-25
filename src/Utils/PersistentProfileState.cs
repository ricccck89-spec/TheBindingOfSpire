using System.Text.Json.Serialization;
using MegaCrit.Sts2.Core.Saves;

namespace BindingOfTheSpire.Utils;

public class PersistentProfileState : ISaveSchema
{
	[JsonPropertyName("schema_version")]
	public int SchemaVersion { get; set; }

	[JsonPropertyName("eden_blessing_available")]
	public bool EdenBlessingAvailable { get; set; }

	[JsonPropertyName("eden_blessing_this_run")]
	public bool EdenBlessingThisRun { get; set; }
}
