// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1018:071e; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_196c, KERNEL::LOCALUNLOCK]
// Callers: [SELECTOBJDLGPROC]

undefined2 __stdcall16far FUN_1018_071e(uint param_1,int param_2)

{
  int iVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  uint uVar5;
  int *piVar6;
  undefined2 unaff_CS;
  undefined2 uVar7;
  int iVar8;
  undefined2 local_12;
  int local_a;
  
  iVar8 = *DAT_10d8_4ef0;
  local_a = -1;
  for (uVar4 = iVar8 + 0x28; uVar4 < iVar8 + 0x73U; uVar4 = uVar4 + 5) {
    if (*(int *)(uVar4 + 3) != 0) {
      if ((param_1 & 2) == 0) {
LAB_1018_0782:
        if ((((param_1 & 0x10) == 0) ||
            (((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 6) == 4 &&
             ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 1) != 0)))) &&
           (local_a = local_a + 1, local_a == param_2)) {
          local_12 = *(undefined2 *)(uVar4 + 3);
          break;
        }
      }
      else if ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 1) == 0) {
        unaff_CS = 0x1050;
        iVar1 = FUN_1050_196c(0,*(undefined2 *)*(undefined2 *)(uVar4 + 3));
        if ((iVar1 == 0) || ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 8) & 0x20) != 0))
        goto LAB_1018_0782;
      }
    }
  }
  if ((((param_2 != local_a) && ((param_1 & 1) != 0)) &&
      (piVar6 = (int *)*(undefined2 *)(iVar8 + 0x3f), piVar6 != (int *)0x0)) &&
     (iVar1 = *piVar6, *(char *)*piVar6 == '\x0f')) {
    iVar3 = *(int *)(iVar1 + 0x26);
    for (uVar4 = iVar1 + 0x28; uVar4 < iVar1 + iVar3 * 5 + 0x28U; uVar4 = uVar4 + 5) {
      if (*(int *)(uVar4 + 3) != 0) {
        if ((param_1 & 2) == 0) {
LAB_1018_083d:
          if ((((param_1 & 0x10) == 0) ||
              (((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 6) == 4 &&
               ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 1) != 0)))) &&
             (local_a = local_a + 1, local_a == param_2)) {
            local_12 = *(undefined2 *)(uVar4 + 3);
            break;
          }
        }
        else if ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 1) == 0) {
          unaff_CS = 0x1050;
          iVar2 = FUN_1050_196c(0,*(undefined2 *)*(undefined2 *)(uVar4 + 3));
          if ((iVar2 == 0) || ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 8) & 0x20) != 0))
          goto LAB_1018_083d;
        }
      }
    }
  }
  if ((((param_2 != local_a) && ((param_1 & 8) != 0)) &&
      (piVar6 = (int *)*(undefined2 *)(iVar8 + 0x6c), piVar6 != (int *)0x0)) &&
     (iVar8 = *piVar6, *(char *)*piVar6 == '\x10')) {
    iVar1 = *(int *)(iVar8 + 0x24);
    for (uVar4 = iVar8 + 0x28; uVar4 < iVar8 + iVar1 * 5 + 0x28U; uVar4 = uVar4 + 5) {
      if (*(int *)(uVar4 + 3) != 0) {
        if ((param_1 & 2) == 0) {
LAB_1018_08f7:
          if ((((param_1 & 0x10) == 0) ||
              (((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 6) == 4 &&
               ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 1) != 0)))) &&
             (local_a = local_a + 1, local_a == param_2)) {
            local_12 = *(undefined2 *)(uVar4 + 3);
            break;
          }
        }
        else if ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 1) == 0) {
          unaff_CS = 0x1050;
          iVar3 = FUN_1050_196c(0,*(undefined2 *)*(undefined2 *)(uVar4 + 3));
          if ((iVar3 == 0) || ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 8) & 0x20) != 0))
          goto LAB_1018_08f7;
        }
      }
    }
  }
  if (param_2 != local_a) {
    if ((param_1 & 4) == 0) {
      local_12 = 0;
    }
    else {
      uVar4 = (uint)*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf4);
      if (uVar4 != 0) {
        iVar8 = 0x97c;
        iVar1 = LOCALLOCK(unaff_CS,((undefined2 *)&DAT_10d8_4a66)[uVar4]);
        piVar6 = (int *)(iVar1 + 2);
        if (*piVar6 != 0) {
          uVar7 = 0x32f0;
          iVar1 = LOCALLOCK(0x32f0,*piVar6);
          iVar8 = *(int *)(iVar1 + 0x26);
          for (uVar5 = iVar1 + 0x28; uVar5 < iVar1 + iVar8 * 5 + 0x28U; uVar5 = uVar5 + 5) {
            if (*(int *)(uVar5 + 3) != 0) {
              if ((param_1 & 2) == 0) {
LAB_1018_09e8:
                if ((((param_1 & 0x10) == 0) ||
                    (((*(byte *)(*(int *)*(undefined2 *)(uVar5 + 3) + 9) & 6) == 4 &&
                     ((*(byte *)(*(int *)*(undefined2 *)(uVar5 + 3) + 9) & 1) != 0)))) &&
                   (local_a = local_a + 1, local_a == param_2)) {
                  local_12 = *(undefined2 *)(uVar5 + 3);
                  break;
                }
              }
              else if ((*(byte *)(*(int *)*(undefined2 *)(uVar5 + 3) + 9) & 1) == 0) {
                uVar7 = 0x1050;
                iVar3 = FUN_1050_196c(0,*(undefined2 *)*(undefined2 *)(uVar5 + 3));
                if ((iVar3 == 0) ||
                   ((*(byte *)(*(int *)*(undefined2 *)(uVar5 + 3) + 8) & 0x20) != 0))
                goto LAB_1018_09e8;
              }
            }
          }
          iVar8 = *piVar6;
          LOCALUNLOCK(uVar7,iVar8);
        }
        LOCALUNLOCK(0x32f0,((undefined2 *)&DAT_10d8_4a66)[uVar4],iVar8);
      }
    }
  }
  return local_12;
}


