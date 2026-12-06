using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal sealed class OutpostPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private RectTransform label;
        private Vector2 resting;
        private void Awake(){label=transform.Find("Label") as RectTransform;if(label!=null)resting=label.anchoredPosition;}
        public void OnPointerDown(PointerEventData data)
        {
            if(data.button==PointerEventData.InputButton.Left && GetComponent<Button>().IsInteractable() && label!=null)
                label.anchoredPosition=resting+new Vector2(0,-2);
        }
        public void OnPointerUp(PointerEventData data)=>ResetLabel();
        public void OnPointerExit(PointerEventData data)=>ResetLabel();
        private void OnDisable()=>ResetLabel();
        private void ResetLabel(){if(label!=null)label.anchoredPosition=resting;}
    }
}
