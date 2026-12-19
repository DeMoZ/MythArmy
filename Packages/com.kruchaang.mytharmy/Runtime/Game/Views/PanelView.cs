using TMPro;
using UnityEngine;

namespace MythArmy
{
    public abstract class PanelView : MonoBehaviour
    {
        protected RunController Controller;
        protected GameUi Ui;

        public bool IsShown
        {
            get { return gameObject.activeSelf; }
        }

        public virtual void Bind(RunController controller, GameUi ui)
        {
            Controller = controller;
            Ui = ui;
            Ui.Style(transform);
            gameObject.SetActive(false);
        }

        public virtual void Show()
        {
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Restyle()
        {
            Ui.Style(transform);
        }

        public abstract void Refresh();
    }
}
