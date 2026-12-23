using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProjectTieCtrl : EffectFlyAbstract
{
    // ProjectTie1, ProjectTie2, ProjectTie3 dung chung script nay,
    // nen ten phai lay theo ten GameObject, khong duoc viet cung "ProjectTie1".
    // Ban sao do Spawner tao ra co ten "ProjectTie2_5" -> bo phan "_5" di.
    public override string GetName()
    {
        string objName = gameObject.name;
        int index = objName.LastIndexOf('_');
        if (index > 0 && int.TryParse(objName.Substring(index + 1), out _))
        {
            return objName.Substring(0, index);
        }
        return objName;
    }
}
