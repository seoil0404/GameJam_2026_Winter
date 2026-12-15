using System.Collections.Generic;
using System.Linq;
using Extension;
using UnityEngine;

namespace Features.Interactable {
[CreateAssetMenu(menuName = "PersonInfo")]
	public class PersonInfo: ScriptableObject {
		[SerializeField] private List<SerializableKvp<string, Color>> _data;
		private Dictionary<string, Color> _backData = null;

		public IReadOnlyDictionary<string, Color> Data => _backData ??= _data
			.ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
	}
}