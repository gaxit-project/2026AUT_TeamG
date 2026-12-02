using UnityEngine;
using UnityEngine.EventSystems;

namespace TeamG.UI
{
    /// <summary>
    /// トグル・ドロップダウンを選んでいるときに、パッドやキーボードの左右で値を変えられるようにする。
    /// 部品（Toggle / Dropdown）と同じオブジェクトに付ける。
    /// </summary>
    public sealed class SettingStepInput : MonoBehaviour, IMoveHandler
    {
        [SerializeField] SettingItem item;

        public void OnMove(AxisEventData eventData)
        {
            if (item == null) return;
            if (eventData.moveDir == MoveDirection.Left) item.Step(-1);
            else if (eventData.moveDir == MoveDirection.Right) item.Step(+1);
        }

        /// <summary>組み立てるときに使う</summary>
        public void SetItem(SettingItem target) => item = target;
    }
}
