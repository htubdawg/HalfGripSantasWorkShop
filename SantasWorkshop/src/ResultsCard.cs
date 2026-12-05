using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HalfGripSantasWorkshop
{
	/// <summary>
	/// The per-car results card (PLAN "Results"), shown on the left of the screen a few seconds after this machine's driver crosses
	/// the finish, so the train and the sleigh stay in view, and kept up to date as the others finish. Drawn with IMGUI over the game's
	/// own screens; flat palette colours on point-filtered one-pixel textures, like the game's.
	/// </summary>
	internal sealed class ResultsCard : MonoBehaviour
	{
		private const float Delay = 4f, Shown = 40f;

		private RunStats stats;
		private Func<bool> beaten;
		private ulong local;
		private float opened = -1f;
		private Texture2D panel, edge;
		private GUIStyle text;

		internal void Setup(RunStats runStats, Func<bool> yetiBeaten, ulong localKey)
		{
			stats = runStats;
			beaten = yetiBeaten;
			local = localKey;
		}

		/// <summary>This machine's driver crossed the line: the card comes up shortly.</summary>
		internal void Open()
		{
			if (opened < 0f)
			{
				opened = Time.unscaledTime + Delay;
			}
		}

		internal bool IsOpen => opened >= 0f;

		private void OnGUI()
		{
			if (opened < 0f || stats == null || Time.unscaledTime < opened || Time.unscaledTime > opened + Shown)
			{
				return;
			}
			try
			{
				Draw();
			}
			catch (Exception e)
			{
				opened = -1f;
				Mod.Log.LogWarning("Santa's Workshop could not draw the results: " + e.Message);
			}
		}

		private void Draw()
		{
			if (panel == null)
			{
				panel = Pixel(new Color32(14, 22, 40, 228));
				edge = Pixel(new Color32(217, 164, 65, 255));
				text = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleLeft, wordWrap = false };
			}
			var rows = stats.Ordered(local);
			bool won = beaten();
			int size = Mathf.Max(12, Screen.height / 42);
			text.fontSize = size;
			float line = size * 1.5f, pad = size;
			float[] columns = { 0f, 11f, 16f, 21f, 27f, 33f };
			float width = size * 39f, height = pad * 2f + line * (rows.Count + 2.4f);
			Rect box = new Rect(size * 1.5f, Screen.height * 0.22f, width, height);
			float border = Mathf.Max(2f, Mathf.Round(size / 6f));
			GUI.DrawTexture(new Rect(box.x - border, box.y - border, box.width + border * 2f, box.height + border * 2f), edge);
			GUI.DrawTexture(box, panel);

			float x = box.x + pad, y = box.y + pad;
			string title = won ? "<color=#FFD700><b>YETI BEATEN</b></color>" : "<color=#FF6A5A><b>YETI ESCAPED</b></color>";
			GUI.Label(new Rect(x, y, width, line), "<b>SANTA'S WORKSHOP</b>   " + title, text);
			y += line * 1.4f;
			string[] heads = { "", "Damage", "Dodges", "Respawns", "Time", "Medal" };
			for (int c = 1; c < heads.Length; c++)
			{
				GUI.Label(new Rect(x + columns[c] * size, y, size * 6f, line), "<color=#B9B9B9>" + heads[c] + "</color>", text);
			}
			y += line;
			foreach (RunStats.Row row in rows)
			{
				string name = row.Key == local ? "<color=#FFD700><b>" + Escape(row.Name) + "</b></color>" : Escape(row.Name);
				var medal = RunStats.MedalFor(row.Time, won);
				string[] cells =
				{
					name, $"{row.Damage:0}", row.Human ? row.Dodges.ToString() : "-", row.Respawns.ToString(),
					row.Finished ? RunStats.Clock(row.Time) : "<color=#B9B9B9>driving</color>", Medal(medal),
				};
				for (int c = 0; c < cells.Length; c++)
				{
					GUI.Label(new Rect(x + columns[c] * size, y, (c == 0 ? 10.5f : 6f) * size, line), cells[c], text);
				}
				y += line;
			}
		}

		private static string Medal(RunStats.Medal medal) => medal switch
		{
			RunStats.Medal.Gold => "<color=#FFD700><b>GOLD</b></color>",
			RunStats.Medal.Silver => "<color=#D8E2EA><b>SILVER</b></color>",
			RunStats.Medal.Bronze => "<color=#D08A4A><b>BRONZE</b></color>",
			_ => "<color=#B9B9B9>-</color>",
		};

		/// <summary>A player's name is text from another machine: no rich-text tags of its own.</summary>
		private static string Escape(string name) => (name ?? "").Replace("<", "(").Replace(">", ")");

		private static Texture2D Pixel(Color32 colour)
		{
			var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
			texture.SetPixel(0, 0, colour);
			texture.Apply();
			return texture;
		}

		private void OnDestroy()
		{
			if (panel != null)
			{
				Object.Destroy(panel);
			}
			if (edge != null)
			{
				Object.Destroy(edge);
			}
		}
	}
}
