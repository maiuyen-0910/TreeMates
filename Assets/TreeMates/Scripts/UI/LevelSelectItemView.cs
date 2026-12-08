using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TreeMates
{
    public sealed class LevelSelectItemView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;
        public void Configure(string displayName,string status,bool unlocked,Action onSelected)
        {
            if (label)
            {
                label.text = Strings.Format("levelStatus", displayName, status);
            }
            if(button==null) button=GetComponent<Button>();
            var feedback = button.GetComponent<UIAudioFeedback>();
            if (!feedback) feedback = button.gameObject.AddComponent<UIAudioFeedback>();
            feedback.SetLocked(!unlocked);
            button.interactable=unlocked;
            button.onClick.RemoveAllListeners();
            if(unlocked && onSelected!=null) button.onClick.AddListener(()=>onSelected());
        }
    }
}
