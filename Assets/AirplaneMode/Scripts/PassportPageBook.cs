using UnityEngine;

namespace AirplaneMode.Home
{
    public sealed class PassportPageBook : MonoBehaviour
    {
        public PassportFlip cover;
        public Transform[] pageHinges;
        [Range(90f, 175f)] public float pageTurnDegrees = 155f;
        [Range(.15f, 1.2f)] public float turnSeconds = .42f;
        public int CurrentPage { get; private set; }
        public int PageCount => pageHinges == null ? 0 : pageHinges.Length;

        void Update()
        {
            if (pageHinges == null) return;
            for (int i = 0; i < pageHinges.Length; i++)
            {
                var page = pageHinges[i];
                if (page == null) continue;
                float angle = cover != null && cover.IsOpen && i < CurrentPage ? pageTurnDegrees : 0f;
                page.localRotation = Quaternion.Slerp(page.localRotation,
                    Quaternion.Euler(0f, angle, 0f), Time.deltaTime * (4f / Mathf.Max(.05f, turnSeconds)));
            }
        }

        public void Next()
        {
            if (cover == null || !cover.IsOpen || CurrentPage >= PageCount) return;
            CurrentPage++;
        }

        public void Previous()
        {
            if (cover == null || !cover.IsOpen || CurrentPage <= 0) return;
            CurrentPage--;
        }

        public void ResetPages() => CurrentPage = 0;
        public void GoTo(int page) => CurrentPage = Mathf.Clamp(page, 0, PageCount);
    }
}
