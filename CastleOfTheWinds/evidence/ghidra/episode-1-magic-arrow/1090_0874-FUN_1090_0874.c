// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:0874; signature and types are provisional.
// Calls: [FUN_1048_00ca, KERNEL::LOCALUNLOCK, FUN_1090_1fd8, FUN_1090_14b2, FUN_1090_1e62, FUN_1058_1178, FUN_1090_1590, FUN_1090_0b14, FUN_1060_4d72, FUN_1090_1564, FUN_1090_2fbe, FUN_1090_153c, FUN_1058_1140, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_10a0_1418, FUN_1090_30a4, FUN_1090_1452, FUN_10a0_14ce, FUN_1090_17c6]
// Callers: [FUN_1090_0c6a, FUN_1090_1140, FUN_1090_0f48, FUN_1090_07a4, FUN_1090_0b9a, FUN_1090_0cd6, FUN_1090_0d76]

undefined2 __stdcall16far FUN_1090_0874(void)

{
  uint *puVar1;
  char *pcVar2;
  char *pcVar3;
  uint uVar4;
  int iVar5;
  uint uVar6;
  undefined2 uVar7;
  int unaff_BP;
  undefined2 uVar8;
  int in_stack_0000000a;
  int *in_stack_0000000c;
  undefined1 *puVar9;
  int *piVar10;
  undefined1 local_60 [80];
  undefined2 local_10;
  uint local_e;
  uint local_c;
  char *local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  uVar8 = 0x2cf0;
  piVar10 = in_stack_0000000c;
  pcVar3 = (char *)LOCALLOCK();
  local_6 = (uint)(byte)pcVar3[1] * 0x12 + 0xbd;
  local_e = (uint)(byte)pcVar3[0x16];
  local_c = (uint)(byte)pcVar3[0x17];
  local_10 = 0;
  if (in_stack_0000000a == 1) {
    uVar4 = FUN_1058_1178(local_c,local_e,DAT_10f8_4d1d,DAT_10f8_4d1c);
    iVar5 = FUN_10a0_14ce(local_c,local_e,DAT_10f8_4d1d,DAT_10f8_4d1c);
    if ((iVar5 == 0) ||
       ((*(byte *)(local_6 + 4) <= uVar4 &&
        ((*(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce3) & 4) == 0)))) {
      local_8 = 0;
    }
    else {
      local_8 = 1;
    }
    if (((((*(uint *)(pcVar3 + 10) & 0x201) == 0) && (uVar4 < *(byte *)(local_6 + 4))) &&
        (local_8 != 0)) && (((pcVar3[10] & 0x80U) != 0 || (iVar5 = FUN_1058_0314(2), iVar5 != 0))))
    {
      pcVar3[10] = pcVar3[10] | 1;
    }
    uVar4 = DAT_10f8_3cfc;
    if ((pcVar3[10] & 1U) == 0) {
      *(uint *)(pcVar3 + 0xe) = DAT_10f8_3cfa;
      *(uint *)(pcVar3 + 0x10) = uVar4;
    }
    else {
      local_6 = FUN_1090_1452(pcVar3);
      if (local_8 != 0) {
        pcVar3[0x18] = DAT_10f8_4d1c;
        pcVar3[0x19] = DAT_10f8_4d1d;
      }
      if ((*(uint *)(pcVar3 + 0x10) <= DAT_10f8_3cfc) &&
         ((pcVar2 = pcVar3, *(uint *)(pcVar3 + 0x10) < DAT_10f8_3cfc ||
          (*(uint *)(pcVar3 + 0xe) < DAT_10f8_3cfa)))) {
        do {
          local_a = pcVar2;
          *(undefined1 *)(*in_stack_0000000c + 0x1a) = 0;
          uVar6 = FUN_1058_1178(pcVar3[0x17],pcVar3[0x16],DAT_10f8_4d1d,DAT_10f8_4d1c);
          uVar4 = DAT_10f8_3cfc;
          if ((pcVar3[10] & 2U) == 0) {
LAB_1090_0a3e:
            if ((uVar6 == 1) && ((pcVar3[0xb] & 4U) != 0)) {
              pcVar3[0xb] = pcVar3[0xb] & 0xfb;
              uVar6 = FUN_1058_1140(pcVar3,0x32);
              puVar1 = (uint *)(pcVar3 + 0xe);
              uVar4 = *puVar1;
              *puVar1 = *puVar1 + uVar6;
              *(uint *)(pcVar3 + 0x10) = *(int *)(pcVar3 + 0x10) + (uint)CARRY2(uVar4,uVar6);
            }
            else if (uVar6 < 2) {
              FUN_1090_1fd8(pcVar3);
LAB_1090_09fc:
              local_10 = 1;
            }
            else {
LAB_1090_0a6e:
              *(uint *)(pcVar3 + 0xe) = DAT_10f8_3cfa;
              *(uint *)(pcVar3 + 0x10) = uVar4;
            }
          }
          else if ((pcVar3[10] & 0x20U) == 0) {
            if ((pcVar3[10] & 4U) == 0) goto LAB_1090_0a6e;
            if ((pcVar3[10] & 0x10U) == 0) {
              if (uVar6 < 2) goto LAB_1090_0a3e;
              if (local_8 == 0) {
                if (pcVar3[0x18] == -1) {
                  if ((pcVar3[0x15] == -1) ||
                     ((*(byte *)((local_e * 0x40 + local_c) * 3 + 0xce3) & 0x20) != 0))
                  goto LAB_1090_09ba;
                  FUN_1090_17c6(pcVar3);
                }
                else {
                  FUN_1090_1590(pcVar3);
                }
              }
              else {
                if ((local_6 != 0) && (iVar5 = FUN_1058_0314(2), iVar5 == 1)) {
                  FUN_1090_1e62(pcVar3);
                  goto LAB_1090_09fc;
                }
                FUN_1090_1564(pcVar3);
              }
            }
            else {
              FUN_1090_153c(pcVar3);
            }
          }
          else {
LAB_1090_09ba:
            FUN_1090_14b2(pcVar3);
          }
          pcVar2 = local_a;
        } while ((*(uint *)(pcVar3 + 0x10) < DAT_10f8_3cfc) ||
                ((*(uint *)(pcVar3 + 0x10) <= DAT_10f8_3cfc &&
                 (*(uint *)(pcVar3 + 0xe) < DAT_10f8_3cfa))));
      }
    }
    uVar8 = 0x10a0;
    FUN_10a0_1418(local_c,local_e,pcVar3);
  }
  else if (in_stack_0000000a == 2) {
    puVar9 = local_60;
    if (*pcVar3 == '\t') {
      uVar8 = 0x72;
    }
    else {
      uVar8 = 0x1d;
    }
    uVar7 = FUN_1090_30a4(0,pcVar3[1]);
    uVar7 = FUN_1060_4d72(0,0,0,0,uVar7,uVar8,puVar9);
    uVar8 = 0x1048;
    FUN_1048_00ca(0,uVar7);
  }
  else if (in_stack_0000000a == 3) {
    FUN_1090_2fbe(pcVar3);
    FUN_1090_0b14(pcVar3);
  }
  LOCALUNLOCK(uVar8,in_stack_0000000c,piVar10);
  return local_10;
}


