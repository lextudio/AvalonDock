using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;

namespace AvalonDock.Platform
{
	/// <summary>The screens of a Mac, in points from the top left corner of the main one.</summary>
	internal static class MacOSScreens
	{
		private const string CG = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
		private const uint MaxScreens = 16;

		[StructLayout(LayoutKind.Sequential)]
		private struct CGRect
		{
			public double X;
			public double Y;
			public double Width;
			public double Height;
		}

		[DllImport(CG)]
		private static extern int CGGetActiveDisplayList(uint maxDisplays, uint[] displays, out uint count);

		[DllImport(CG)]
		private static extern CGRect CGDisplayBounds(uint display);

		/// <summary>Gets the bounds of the screens.</summary>
		/// <returns>The bounds, or an empty array when the system does not tell.</returns>
		internal static Rect[] GetBounds()
		{
			var displays = new uint[MaxScreens];
			if (CGGetActiveDisplayList(MaxScreens, displays, out var count) != 0) return Array.Empty<Rect>();
			return displays.Take((int)count).Select(CGDisplayBounds).Select(b => new Rect(b.X, b.Y, b.Width, b.Height)).ToArray();
		}

		/// <summary>Moves a dragged window so far that macOS takes it for one of the screen with the pointer.</summary>
		/// <remarks>
		/// Each screen has its own spaces unless the user turned that off: a window that reaches over two screens is shown
		/// only on the one that has more of it. A window under a pointer near the edge would be out of sight.
		/// </remarks>
		/// <param name="window">The bounds the window is to get.</param>
		/// <param name="pointer">The pointer.</param>
		/// <param name="screens">The bounds of all screens.</param>
		/// <returns>The top left corner of the window.</returns>
		internal static Point KeepWithPointer(Rect window, Point pointer, IReadOnlyList<Rect> screens)
		{
			var own = screens.FirstOrDefault(s => pointer.X >= s.Left && pointer.X < s.Right && pointer.Y >= s.Top && pointer.Y < s.Bottom);
			if (own.Width <= 0 || own.Height <= 0) return window.TopLeft;

			var part = Area(own, window);
			if (!screens.Any(s => s != own && Area(s, window) >= part)) return window.TopLeft;

			// The middle of the window a little inside the screen gives this one the larger part.
			const double Inside = 8;
			return new Point(
				Clamp(window.X, own.Left - (window.Width / 2) + Inside, own.Right - (window.Width / 2) - Inside),
				Clamp(window.Y, own.Top, own.Bottom - (window.Height / 2) - Inside));
		}

		private static double Area(Rect screen, Rect window)
		{
			var common = Rect.Intersect(screen, window);
			return common.IsEmpty ? 0 : common.Width * common.Height;
		}

		private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(value, max));
	}
}