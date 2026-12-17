using System;

namespace C7GameData {
	public static class CodexLinkKey {
		public const string Prefix = "key:";
		private const string MenuPrefix = "MENU_";

		public static string Parse(string meta) {
			if (string.IsNullOrWhiteSpace(meta)) {
				return null;
			}
			if (!meta.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) {
				return null;
			}
			string key = meta.Substring(Prefix.Length).Trim();
			return key.Length == 0 ? null : key;
		}

		public static string Normalize(string key) {
			if (string.IsNullOrWhiteSpace(key)) {
				return null;
			}
			return key.Trim();
		}

		public static string ParseMenuSectionName(string key) {
			string normalized = Normalize(key);
			if (normalized == null || !normalized.StartsWith(MenuPrefix, StringComparison.OrdinalIgnoreCase)) {
				return null;
			}
			string sectionName = normalized.Substring(MenuPrefix.Length).Replace("_", "");
			return sectionName.Length == 0 ? null : sectionName;
		}
	}
}
