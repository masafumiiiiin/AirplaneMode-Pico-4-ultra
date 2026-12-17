using TMPro;
using UnityEngine;
namespace AirplaneMode.PassportV4
{
 [RequireComponent(typeof(TMP_Text))]public sealed class PassportPreviewText:MonoBehaviour
 {
  [TextArea]public string previewText;
  [TextArea]public string emptyText="—";
  public void Apply(bool preview)=>GetComponent<TMP_Text>().text=preview?previewText:emptyText;
 }
}
