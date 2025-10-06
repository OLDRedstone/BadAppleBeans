using RhythmBase.Global.Components;
using SkiaSharp;

namespace RhythmBase
{
	public class QuadTree
	{
		public bool? IsBlack { get; private set; } = null;
		public QuadTree? LeftTop { get; private set; } = null;
		public QuadTree? RightTop { get; private set; } = null;
		public QuadTree? LeftBottom { get; private set; } = null;
		public QuadTree? RightBottom { get; private set; } = null;
		private static (bool isUniform, bool isBlack) IsRegionUniform(SKBitmap bmp, SKRectI rect)
		{
			if (rect.Width <= 0 || rect.Height <= 0)
				return (true, false);
			bool allBlack = true;
			bool allWhite = true;
			for (int x = rect.Left; x < rect.Right; x++)
			{
				for (int y = rect.Top; y < rect.Bottom; y++)
				{
					SKColor color = bmp.GetPixel(x, y);
					bool isBlack = color.Red > 127;
					allBlack = allBlack && isBlack;
					allWhite = allWhite && !isBlack;
				}
			}
			if (allBlack) return (true, true);
			else if (allWhite) return (true, false);
			else return (false, false);
		}
		public static QuadTree BuildQuadTree(SKBitmap bmp, SKRectI rect, int maxDepth)
		{
			var (isUniform, isBlack) = IsRegionUniform(bmp, rect);
			if (isUniform || maxDepth == 0 || rect.Width == 1 || rect.Height == 1)
			{
				return new QuadTree() { IsBlack = isBlack };
			}
			else
			{
				int x = rect.Left;
				int y = rect.Top;
				int hw = rect.Width / 2;
				int hh = rect.Height / 2;
				int w1 = rect.Width - hw;
				int h1 = rect.Height - hh;
				return new QuadTree()
				{
					LeftTop = BuildQuadTree(bmp, SKRectI.Create(x, y, hw, hh), maxDepth - 1),
					RightTop = BuildQuadTree(bmp, SKRectI.Create((x + hw), y, w1, hh), maxDepth - 1),
					LeftBottom = BuildQuadTree(bmp, SKRectI.Create(x, (y + hh), hw, h1), maxDepth - 1),
					RightBottom = BuildQuadTree(bmp, SKRectI.Create((x + hw), (y + hh), w1, h1), maxDepth - 1),
				};
			}
		}
		public RDRectNI[] QuadTreeToRects(int x, int y, int w, int h)
		{
			if (IsBlack == true)
			{
				return [new RDRectNI(new RDPointNI(x, y), new RDSizeNI(w, h))];
			}
			else if (IsBlack == false)
			{
				return [];
			}
			else
			{
				int hw = w / 2;
				int hh = h / 2;
				int w1 = w - hw;
				int h1 = h - hh;
				return
				[
					.. LeftTop!.QuadTreeToRects(x, y, hw, hh),
					.. RightTop!.QuadTreeToRects(x + hw, y, w1, hh),
					.. LeftBottom!.QuadTreeToRects(x, y + hh, hw, h1),
					.. RightBottom!.QuadTreeToRects(x + hw, y + hh, w1, h1),
				];
			}
		}
	}
}
