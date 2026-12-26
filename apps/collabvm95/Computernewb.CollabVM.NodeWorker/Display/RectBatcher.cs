namespace Computernewb.CollabVM.NodeWorker.Display
{
	public static class RectBatcher
	{
		public static Rect Batch(IEnumerable<Rect> rects, Size fbSize)
		{
			var mergedX = fbSize.Width;
			var mergedY = fbSize.Height;
			var mergedWidth = 0;
			var mergedHeight = 0;

			if (rects.Count() == 0)
			{
				return new Rect
				{
					X = 0,
					Y = 0,
					Width = 0,
					Height = 0,
				};
			}

			if (rects.Count() == 1)
			{
				return rects.First();
			}

			foreach (var rect in rects)
			{
				if (rect.X < mergedX)
					mergedX = rect.X;
				if (rect.Y < mergedY)
					mergedY = rect.Y;
			}

			foreach (var rect in rects)
			{
				if (rect.Height + rect.Y > mergedHeight + mergedY)
					mergedHeight = rect.Height + rect.Y - mergedY;
				if (rect.Width + rect.X > mergedWidth + mergedX)
					mergedWidth = rect.Width + rect.X - mergedX;
			}

			return new Rect
			{
				X = mergedX,
				Y = mergedY,
				Width = mergedWidth,
				Height = mergedHeight,
			};
		}
	}
}
