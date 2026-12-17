using UnityEngine;

namespace AirplaneMode.Home
{
    public sealed class PassportCoverTouch : MonoBehaviour
    {
        public PassportFlip cover;
        public PassportPageBook book;
        public PassportArchiveView pages;
        public SpatialHomeCard card;
        public void Touch()
        {
            var shell=FindAnyObjectByType<AirplaneMode.PassportV4.PassportShellController>(FindObjectsInactive.Include);
            if(shell!=null){shell.Toggle();card?.Hide();return;}
            if(cover==null)return;
            cover.Toggle();
            if(cover.recordPage!=null)cover.recordPage.SetActive(cover.IsOpen);
            if(cover.IsOpen)pages?.ShowPage(0);
            else book?.ResetPages();
            card?.Hide();
        }
    }
}
