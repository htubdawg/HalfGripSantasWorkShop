using BepInEx.Configuration;
using BepInEx.Logging;
using HalfGripTools;
using UnityEngine.SceneManagement;

namespace HalfGripSantasWorkshop
{
	/// <summary>
	/// Santa's Workshop: a one-lap Christmas track raced cooperatively against a Yeti on a tractor trailer (see <c>docs/PLAN.md</c>).
	///
	/// Like Open World, settings here are only what is local to one player: everything that decides the fight (the Yeti's health,
	/// phases, attacks) must be the same for everybody in a room, so it is never a config value.
	/// </summary>
	public class Mod : HalfGripMod
	{
		internal static ManualLogSource Log;
		internal static ConfigEntry<bool> TestMode;
		internal static ConfigEntry<bool> Verbose;

		/// <summary>A detail line for the log: only written when Debug.VerboseLog is on.</summary>
		internal static void Info(string text)
		{
			if (Verbose != null && Verbose.Value)
			{
				Log.LogInfo(text);
			}
		}

		public override void Load(ModContext ctx)
		{
			Log = ctx.Log;
			TestMode = ctx.Config.Bind("Map", "TestMode", false, "Start solo races on the Santa's Workshop test course.");
			Verbose = ctx.Config.Bind("Debug", "VerboseLog", false, "Write the detailed log to the BepInEx log. Off, only warnings and errors are logged.");

			MapEntry.Ensure();
			ctx.OnSceneLoaded(scene =>
			{
				MapEntry.Ensure();
				Track.OnSceneLoaded(scene, ctx.Folder);
			});
			SceneManager.sceneUnloaded += Track.OnSceneUnloaded;
			ctx.OnUnload(MapEntry.Remove);
			ctx.PatchAll();
		}

		public override void Unload()
		{
			SceneManager.sceneUnloaded -= Track.OnSceneUnloaded;
			Track.Unload();
		}
	}
}
