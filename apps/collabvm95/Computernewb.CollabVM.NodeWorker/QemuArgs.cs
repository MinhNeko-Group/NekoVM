using System.Text;

namespace Computernewb.CollabVM.NodeWorker.Hypervisors;

public static class QemuArgs
{
	public static IEnumerable<string> Expand(IEnumerable<string> args)
	{
		foreach (var arg in args)
		{
			foreach (var token in Split(arg))
			{
				yield return token;
			}
		}
	}

	public static IEnumerable<string> Split(string input)
	{
		var tokens = new List<string>();
		var current = new StringBuilder();
		var inQuotes = false;

		for (var i = 0; i < input.Length; i++)
		{
			var c = input[i];
			if (c == '"')
			{
				inQuotes = !inQuotes;
				continue;
			}

			if (c == '\\' && i + 1 < input.Length)
			{
				var next = input[i + 1];
				if (next == '"' || next == '\\')
				{
					current.Append(next);
					i++;
					continue;
				}
			}

			if (char.IsWhiteSpace(c) && !inQuotes)
			{
				if (current.Length > 0)
				{
					tokens.Add(current.ToString());
					current.Clear();
				}
				continue;
			}

			current.Append(c);
		}

		if (current.Length > 0)
		{
			tokens.Add(current.ToString());
		}

		return tokens;
	}
}
