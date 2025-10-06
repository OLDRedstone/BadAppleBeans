using RhythmBase.Global.Components;
using RhythmBase.RhythmDoctor.Components;
using RhythmBase.RhythmDoctor.Events;
using RhythmBase.RhythmDoctor.Extensions;
using SkiaSharp;

namespace RhythmBase
{
	public class BadApple
	{
		private struct Action() : IComparable<Action>
		{
			public int Start;
			public int End;
			public RDRectNI Target;
			public int CompareTo(Action other) => Start.CompareTo(other.Start);
			public bool Conflicts(Action other) => !(End <= other.Start || Start >= other.End);
			public override string ToString()
			{
				return $"{Start}->{End} @ {Target}";
			}
		}
		private class ActionState<TState> : SortedSet<Action> where TState : IEquatable<TState>
		{
			public TState CurrentRect;
		}
		public required int FrameCount { get; set; }
		public int Depth { get; set; } = 6;
		public int Size { get; set; } = 1000;
		public RDLevel Run()
		{
			var rectRanges = new System.Collections.Concurrent.ConcurrentDictionary<RDRectNI, SortedSet<int>>();
			int processedFrames = 0;
			Parallel.For(0, FrameCount, i =>
			{
				RDRectNI[] rects = GetRDRects(GetFrame(i));
				foreach (var rect in rects)
				{
					rectRanges.AddOrUpdate(rect,
						_ => [i],
						(_, list) =>
						{
							lock (list)
							{
								list.Add(i);
								return list;
							}
						});
				}
				int processed = Interlocked.Increment(ref processedFrames);
				if (processed % 50 == 0)
				{
					Console.SetCursorPosition(0, Console.GetCursorPosition().Top);
					float percent = processed * 100f / FrameCount;
					Console.Write($"Processed frames {processed}/{FrameCount} [{new string('=', (int)percent)}{new string(' ', 100 - (int)percent)}] ({processed * 100f / FrameCount:F2}%)");
				}
			});
			Console.WriteLine("Frames Done.");
			List<Action> actions = [];
			foreach (var item in rectRanges)
			{
				int? prev = null;
				int start = -1;
				foreach (var frame in item.Value.OrderBy(x => x))
				{
					if (prev == null || frame != prev + 1)
					{
						if (prev != null)
						{
							actions.Add(new Action()
							{
								Start = start,
								End = prev.Value + 1,
								Target = item.Key
							});
						}
						start = frame;
					}
					prev = frame;
				}
				if (prev != null)
				{
					actions.Add(new Action()
					{
						Start = start,
						End = prev.Value + 1,
						Target = item.Key
					});
				}
			}
			actions.Sort();

			List<ActionState<RDRectNI>> decos = [];
			for (int i1 = 0; i1 < actions.Count; i1++)
			{
				Action action = actions[i1];
				int bestIndex = -1;
				int maxIdle = -1;
				for (int i = 0; i < decos.Count; i++)
				{
					var deco = decos[i];
					if (deco.CurrentRect.Equals(action.Target) && deco.All(a => !a.Conflicts(action)))
					{
						bestIndex = i;
						break;
					}
				}
				if (bestIndex == -1 && decos.Count < Size)
				{
					var newDeco = new ActionState<RDRectNI> { CurrentRect = action.Target };
					newDeco.Add(action);
					decos.Add(newDeco);
					continue;
				}
				if (bestIndex == -1)
				{
					for (int i = 0; i < decos.Count; i++)
					{
						var deco = decos[i];
						if (deco.All(a => !a.Conflicts(action)))
						{
							int lastEnd = deco.Where(a => a.Target.Equals(action.Target) && a.End <= action.Start)
											  .Select(a => a.End).DefaultIfEmpty(0).Max();
							int idle = action.Start - lastEnd;
							if (idle > maxIdle)
							{
								maxIdle = idle;
								bestIndex = i;
							}
						}
					}
				}
				if (bestIndex == -1)
				{
					for (int i = 0; i < decos.Count; i++)
					{
						var deco = decos[i];
						if (deco.All(a => !a.Conflicts(action)))
						{
							bestIndex = i;
							break;
						}
					}
				}
				if (bestIndex == -1)
				{
					throw new InvalidOperationException("No available deco found.");
				}
				decos[bestIndex].Add(action);
				decos[bestIndex].CurrentRect = action.Target;
				if (i1 % 100 == 0)
				{
					Console.SetCursorPosition(0, Console.GetCursorPosition().Top);
					float percent = i1 * 100f / actions.Count;
					Console.Write($"Processed action {i1}/{actions.Count} [{new string('=', (int)percent)}{new string(' ', 100 - (int)percent)}] ({i1 * 100f / actions.Count:F2}%)");
				}
			}
			Console.WriteLine("Actions Done.");
			RDLevel level = new()
			{
				Settings =
				{
					Author = "obugs",
					Artist = "Masayoshi Minoshima",
					Song = "Bad Apple!! feat. nomico",
					PreviewImage = "black.png",
					PreviewSongStartTime = TimeSpan.FromSeconds(0),
					PreviewSongDuration = TimeSpan.FromSeconds(10),
				}
			};
			for (int i1 = 0; i1 < decos.Count; i1++)
			{
				ActionState<RDRectNI>? deco = decos[i1];
				Decoration d = new()
				{
					Visible = false,
				};
				level.Decorations.Add(d);
				RDRectN pre = default;
				List<Action> list = [.. deco];
				for (int i = 0; i < list.Count; i++)
				{
					Action action = list[i];
					if (action.Target != pre)
					{
						pre = Transform(action.Target, 720, 480);
						d.Add(new Move()
						{
							Beat = level.BeatOf(TimeSpan.FromSeconds(action.Start / 30f)),
							Position = pre.Location,
							Scale = new RDSizeN(pre.Width * 3.52f / 32f, pre.Height * 1.98f / 31f),
							Pivot = new(0, 0),
						});
					}
					if (i == 0)
					{
						d.Add(new SetVisible() { Visible = true, Beat = level.BeatOf(TimeSpan.FromSeconds(action.Start / 30f)) });
					}
					else if (list[i - 1].End != action.Start)
					{
						d.Add(new SetVisible() { Visible = false, Beat = level.BeatOf(TimeSpan.FromSeconds(list[i - 1].End / 30f)) });
						d.Add(new SetVisible() { Visible = true, Beat = level.BeatOf(TimeSpan.FromSeconds(action.Start / 30f)) });
					}
					if (i == list.Count - 1)
					{
						d.Add(new SetVisible() { Visible = false, Beat = level.BeatOf(TimeSpan.FromSeconds(action.End / 30f)) });
					}
				}
				if (i1 % 100 == 0)
				{
					Console.SetCursorPosition(0, Console.GetCursorPosition().Top);
					float percent = i1 * 100f / decos.Count;
					Console.Write($"Processed deco {i1}/{decos.Count} [{new string('=', (int)percent)}{new string(' ', 100 - (int)percent)}] ({i1 * 100f / decos.Count:F2}%)");
				}
			}
			Console.WriteLine("Decos Done.");
			level.Add(new PlaySong() { Song = { Filename = "bad apple.wav" } });
			for (int i = 0; i < 3; i++)
			{
				level.Add(new FinishLevel() { Beat = level.BeatOf(TimeSpan.FromSeconds(FrameCount / 30f)) });
			}
			Console.WriteLine($"Rect count: {rectRanges.Count}");
			Console.WriteLine($"Action count: {actions.Count}");
			Console.WriteLine($"Decos count: {decos.Count}");
			Console.WriteLine($"Event count: {level.Count}");
			return level;
		}
		private RDRectNI[] GetRDRects(SKBitmap frame)
		{
			int width = frame.Width;
			int height = frame.Height;
			int width43 = 540;//(int)(frame.Height * 1.13f);
			int height43 = 476;
			SKRectI area = SKRectI.Create((width - width43) / 2, (height - height43) / 2, width43, height43);
			return QuadTree.BuildQuadTree(frame, area, Depth).QuadTreeToRects((width - width43) / 2, (height - height43) / 2, width43, height43);
		}
		private RDRectN Transform(RDRectNI rect, float width, float height)
		{
			return new RDRectN(
				rect.Left * 100f / width,
				(height - rect.Bottom) * 100f / height,
				rect.Right * 100f / width,
				(height - rect.Top) * 100f / height);
		}
		static SKBitmap GetFrame(int frameNumber) => SKBitmap.Decode($@"E:\30698\Videos\新建文件夹\Timeline 1_{frameNumber:D8}.png");
	}
	public record struct RectRange(int Frame, RDRectNI Rect) : IComparable<RectRange>
	{
		public int CompareTo(RectRange other) => Frame.CompareTo(other.Frame);
	}
}
