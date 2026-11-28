using Nightfall;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class GcrAudioBindingTests
{
    [TestCase(CarriedWeapon.M4A1, "m4a1_fire")]
    [TestCase(CarriedWeapon.Akmn, "akmn_fire")]
    [TestCase(CarriedWeapon.McxSpear, "mcx_spear_fire")]
    public void RegisteredShotMatchesWeapon(CarriedWeapon weapon, string clipName)
    {
        Assert.AreEqual(clipName, GcrWeaponAudio.Shot(weapon).name);
    }

    [TestCase(CarriedWeapon.Sidearm)]
    [TestCase(CarriedWeapon.Knife)]
    public void WeaponsAbsentFromGcrHaveNoModShot(CarriedWeapon weapon)
    {
        Assert.IsNull(GcrWeaponAudio.Shot(weapon));
    }

    [TestCase(CarriedWeapon.Akmn, "mag_reload", 2, .3429f, "ak74m_empty_magout")]
    [TestCase(CarriedWeapon.Akmn, "mag_reload_empty", 4, 1.0667f, "ak74m_empty_magout")]
    [TestCase(CarriedWeapon.McxSpear, "mag_reload", 6, .5f, "m4new_magout2")]
    [TestCase(CarriedWeapon.McxSpear, "mag_reload_empty", 9, 0f, "m4new_smallmove2")]
    [TestCase(CarriedWeapon.McxSpear, "mag_reload_charge", 9, 0f, "m4new_smallmove3")]
    public void ReloadTimelinesReferenceImportedClips(CarriedWeapon weapon, string motion, int expectedCount,
        float firstTime, string firstClip)
    {
        var library = Resources.Load<GcrWeaponAudio>("GcrWeaponAudio");
        var bindings = new SerializedObject(library).FindProperty("weapons");
        for (int i = 0; i < bindings.arraySize; i++)
        {
            var binding = bindings.GetArrayElementAtIndex(i);
            if (binding.FindPropertyRelative("weapon").intValue != (int)weapon) continue;
            var cues = binding.FindPropertyRelative("cues");
            int count = 0;
            float previous = -1f;
            for (int j = 0; j < cues.arraySize; j++)
            {
                var cue = cues.GetArrayElementAtIndex(j);
                if (cue.FindPropertyRelative("motion").stringValue != motion) continue;
                var clip = cue.FindPropertyRelative("clip").objectReferenceValue as AudioClip;
                float time = cue.FindPropertyRelative("time").floatValue;
                Assert.IsNotNull(clip);
                Assert.Greater(time, previous);
                if (count == 0)
                {
                    Assert.AreEqual(firstTime, time, .00001f);
                    Assert.AreEqual(firstClip, clip.name);
                }
                previous = time;
                count++;
            }
            Assert.AreEqual(expectedCount, count);
            return;
        }
        Assert.Fail("Missing audio binding for " + weapon);
    }
}
