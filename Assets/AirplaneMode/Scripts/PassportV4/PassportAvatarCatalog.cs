using System;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;
namespace AirplaneMode.PassportV4
{
 [Serializable] public sealed class PassportAvatarOption {public string id;public Sprite image;}
 [CreateAssetMenu(menuName="Airplane Mode/Passport/Avatar catalogue")]
 public sealed class PassportAvatarCatalog:ScriptableObject
 {
  public string defaultAvatarId;
  public PassportAvatarOption[] options=Array.Empty<PassportAvatarOption>();
 }
}

