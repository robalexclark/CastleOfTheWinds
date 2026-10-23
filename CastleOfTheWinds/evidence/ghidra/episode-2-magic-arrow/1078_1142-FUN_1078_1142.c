// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:1142; signature and types are provisional.
// Calls: [FUN_1078_4198, FUN_1078_3672, FUN_1078_36fc, FUN_1040_1176, FUN_1040_113e, FUN_1088_1504, FUN_1078_3724, FUN_1078_5578, FUN_1088_144e, FUN_1078_3612, FUN_1048_4fd4, FUN_1078_3750, FUN_1078_3986, KERNEL::LOCALLOCK, FUN_1040_031a, FUN_1030_00ca, FUN_1078_4022, FUN_1078_5488, FUN_1078_13e2, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1078_2a66, FUN_1078_1b8e, FUN_1078_15b0, FUN_1078_2518, FUN_1078_0ed4, FUN_1078_2d50, FUN_1078_1aa0, FUN_1078_200e, FUN_1078_1a34, FUN_1078_1964, FUN_1078_278c, FUN_1078_3074, FUN_1078_1d60, FUN_1078_2206]

undefined2 __stdcall16far FUN_1078_1142(void)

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
  uStack_4 = 0x10d8;
  uVar8 = 0x32f0;
  piVar10 = in_stack_0000000c;
  pcVar3 = (char *)LOCALLOCK();
  local_6 = (uint)(byte)pcVar3[1] * 0x12 + 0xbd;
  local_e = (uint)(byte)pcVar3[0x16];
  local_c = (uint)(byte)pcVar3[0x17];
  local_10 = 0;
  if (in_stack_0000000a == 1) {
    uVar4 = FUN_1040_1176(local_c,local_e,DAT_10d8_4e23,DAT_10d8_4e22);
    iVar5 = FUN_1088_1504(local_c,local_e,DAT_10d8_4e23,DAT_10d8_4e22);
    if ((iVar5 == 0) ||
       ((*(byte *)(local_6 + 4) <= uVar4 &&
        ((*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf3) & 4) == 0)))) {
      local_8 = 0;
    }
    else {
      local_8 = 1;
    }
    if (((((*(uint *)(pcVar3 + 10) & 0x201) == 0) && (uVar4 < *(byte *)(local_6 + 4))) &&
        (local_8 != 0)) && (((pcVar3[10] & 0x80U) != 0 || (iVar5 = FUN_1040_031a(2), iVar5 != 0))))
    {
      pcVar3[10] = pcVar3[10] | 1;
    }
    uVar4 = DAT_10d8_3d0c;
    if ((pcVar3[10] & 1U) == 0) {
      *(uint *)(pcVar3 + 0xe) = DAT_10d8_3d0a;
      *(uint *)(pcVar3 + 0x10) = uVar4;
    }
    else {
      local_6 = FUN_1078_3612(pcVar3);
      if (local_8 != 0) {
        pcVar3[0x18] = DAT_10d8_4e22;
        pcVar3[0x19] = DAT_10d8_4e23;
      }
      if ((*(uint *)(pcVar3 + 0x10) <= DAT_10d8_3d0c) &&
         ((pcVar2 = pcVar3, *(uint *)(pcVar3 + 0x10) < DAT_10d8_3d0c ||
          (*(uint *)(pcVar3 + 0xe) < DAT_10d8_3d0a)))) {
        do {
          local_a = pcVar2;
          *(undefined1 *)(*in_stack_0000000c + 0x1a) = 0;
          uVar6 = FUN_1040_1176(pcVar3[0x17],pcVar3[0x16],DAT_10d8_4e23,DAT_10d8_4e22);
          uVar4 = DAT_10d8_3d0c;
          if ((pcVar3[10] & 2U) == 0) {
LAB_1078_130c:
            if ((uVar6 == 1) && ((pcVar3[0xb] & 4U) != 0)) {
              pcVar3[0xb] = pcVar3[0xb] & 0xfb;
              uVar6 = FUN_1040_113e(pcVar3,0x32);
              puVar1 = (uint *)(pcVar3 + 0xe);
              uVar4 = *puVar1;
              *puVar1 = *puVar1 + uVar6;
              *(uint *)(pcVar3 + 0x10) = *(int *)(pcVar3 + 0x10) + (uint)CARRY2(uVar4,uVar6);
            }
            else if (uVar6 < 2) {
              FUN_1078_4198(pcVar3);
LAB_1078_12ca:
              local_10 = 1;
            }
            else {
LAB_1078_133c:
              *(uint *)(pcVar3 + 0xe) = DAT_10d8_3d0a;
              *(uint *)(pcVar3 + 0x10) = uVar4;
            }
          }
          else if ((pcVar3[10] & 0x20U) == 0) {
            if ((pcVar3[10] & 4U) == 0) goto LAB_1078_133c;
            if ((pcVar3[10] & 0x10U) == 0) {
              if (uVar6 < 2) goto LAB_1078_130c;
              if (local_8 == 0) {
                if (pcVar3[0x18] == -1) {
                  if ((pcVar3[0x15] == -1) ||
                     ((*(byte *)((local_e * 0x40 + local_c) * 3 + 0xcf3) & 0x20) != 0))
                  goto LAB_1078_1288;
                  FUN_1078_3986(pcVar3);
                }
                else {
                  FUN_1078_3750(pcVar3);
                }
              }
              else {
                if ((local_6 != 0) && (iVar5 = FUN_1040_031a(2), iVar5 == 1)) {
                  FUN_1078_4022(pcVar3);
                  goto LAB_1078_12ca;
                }
                FUN_1078_3724(pcVar3);
              }
            }
            else {
              FUN_1078_36fc(pcVar3);
            }
          }
          else {
LAB_1078_1288:
            FUN_1078_3672(pcVar3);
          }
          pcVar2 = local_a;
        } while ((*(uint *)(pcVar3 + 0x10) < DAT_10d8_3d0c) ||
                ((*(uint *)(pcVar3 + 0x10) <= DAT_10d8_3d0c &&
                 (*(uint *)(pcVar3 + 0xe) < DAT_10d8_3d0a))));
      }
    }
    uVar8 = 0x1088;
    FUN_1088_144e(local_c,local_e,pcVar3);
  }
  else if (in_stack_0000000a == 2) {
    puVar9 = local_60;
    if (*pcVar3 == '\t') {
      uVar8 = 0x72;
    }
    else {
      uVar8 = 0x1d;
    }
    uVar7 = FUN_1078_5578(0,pcVar3[1]);
    uVar7 = FUN_1048_4fd4(0,0,0,0,uVar7,uVar8,puVar9);
    uVar8 = 0x1030;
    FUN_1030_00ca(0,uVar7);
  }
  else if (in_stack_0000000a == 3) {
    FUN_1078_5488(pcVar3);
    FUN_1078_13e2(pcVar3);
  }
  LOCALUNLOCK(uVar8,in_stack_0000000c,piVar10);
  return local_10;
}


