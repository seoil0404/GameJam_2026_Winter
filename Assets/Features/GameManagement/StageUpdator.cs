using System;
using Features.UI;
using UnityEngine;

namespace Features.GameManagement {
	public static class StageUpdator {
		public static int Stage { get; private set; } = -1;

		public static void InStage(int pStage, SerifData pData) {
			//if (pStage <= Stage) return;
			Stage = pStage;
			UIManager.Instance.Serif.Request(pData);
		}
	}
}