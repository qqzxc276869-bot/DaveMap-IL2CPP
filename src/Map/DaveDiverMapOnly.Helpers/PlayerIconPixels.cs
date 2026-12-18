using System;
using System.Collections.Generic;
using UnityEngine;

namespace DaveDiverMapOnly.Helpers;

internal static class PlayerIconPixels
{
	internal static Rect Prepare(Color32[] pixels, int width, int height)
	{
		if (pixels == null || width <= 0 || height <= 0 || pixels.Length != width * height)
		{
			throw new ArgumentException("Invalid player icon pixels");
		}
		bool[] visited = new bool[pixels.Length];
		Queue<int> queue = new Queue<int>();
		for (int i = 0; i < width; i++)
		{
			Visit(i, 0);
			Visit(i, height - 1);
		}
		for (int j = 0; j < height; j++)
		{
			Visit(0, j);
			Visit(width - 1, j);
		}
		while (queue.Count != 0)
		{
			int num = queue.Dequeue();
			int num2 = num % width;
			int num3 = num / width;
			if (num2 > 0)
			{
				Visit(num2 - 1, num3);
			}
			if (num2 + 1 < width)
			{
				Visit(num2 + 1, num3);
			}
			if (num3 > 0)
			{
				Visit(num2, num3 - 1);
			}
			if (num3 + 1 < height)
			{
				Visit(num2, num3 + 1);
			}
		}
		int num4 = width;
		int num5 = height;
		int num6 = -1;
		int num7 = -1;
		for (int k = 0; k < height; k++)
		{
			for (int l = 0; l < width; l++)
			{
				if (pixels[k * width + l].a != 0)
				{
					num4 = Math.Min(num4, l);
					num5 = Math.Min(num5, k);
					num6 = Math.Max(num6, l);
					num7 = Math.Max(num7, k);
				}
			}
		}
		return (num6 < num4) ? new Rect(0f, 0f, width, height) : new Rect(num4, num5, num6 - num4 + 1, num7 - num5 + 1);
		void Visit(int x, int y)
		{
			int num8 = y * width + x;
			if (!visited[num8])
			{
				visited[num8] = true;
				Color32 color = pixels[num8];
				if (color.a == 0 || (color.r <= 3 && color.g <= 3 && color.b <= 3))
				{
					color.a = 0;
					pixels[num8] = color;
					queue.Enqueue(num8);
				}
			}
		}
	}
}
