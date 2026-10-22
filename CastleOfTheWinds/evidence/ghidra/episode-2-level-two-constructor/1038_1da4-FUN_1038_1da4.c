// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:1da4; signature and types are provisional.
// Calls: [FUN_1070_0000, KERNEL::LOCALUNLOCK, FUN_1050_0162, FUN_1040_04fa, FUN_1050_07c0, FUN_1050_00f0, FUN_1050_00a8, KERNEL::LOCALLOCK, FUN_1050_0066]
// Callers: [FUN_1038_0c6c]

void __cdecl16far FUN_1038_1da4(void)

{
  byte bVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  int iVar6;
  byte *pbVar7;
  int unaff_BP;
  undefined2 uVar8;
  int local_10;
  int local_e;
  int local_c;
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_a = *(int *)(DAT_10d8_0096 * 0x24 + 0x3d98);
  uVar2 = (local_a - DAT_10d8_4d66) + 5;
  uVar5 = 0xc - DAT_10d8_4d66;
  uVar5 = (uVar2 - uVar5 & ~-(uint)(uVar2 < uVar5)) + uVar5;
  iVar6 = 0xb - DAT_10d8_4d66;
  uVar2 = iVar6 * 2;
  local_8 = (uVar5 + iVar6 * -2 & -(uint)(uVar5 < uVar2)) + uVar2;
  local_6 = 0;
  if (0 < (int)((uVar5 + iVar6 * -2 & -(uint)(uVar5 < uVar2)) + uVar2)) {
    do {
      uVar8 = 0x1040;
      iVar6 = FUN_1040_04fa(2,&local_10,&local_e);
      if (iVar6 == 0) {
        return;
      }
      pbVar7 = (byte *)((local_e * 0x40 + local_10) * 3 + 0xcf4);
      if (*pbVar7 == 0) {
        uVar8 = 0x1070;
        bVar1 = FUN_1070_0000(&local_c);
        *pbVar7 = bVar1;
      }
      else {
        local_c = ((undefined2 *)&DAT_10d8_4a66)[*pbVar7];
      }
      if (local_c != 0) {
        iVar6 = LOCALLOCK(uVar8,local_c);
        iVar3 = FUN_1050_00a8();
        *(int *)(iVar6 + 2) = iVar3;
        if (iVar3 != 0) {
          iVar3 = FUN_1050_07c0(0x20,0,0,local_a);
          if (iVar3 == 0) {
LAB_1038_1ebc:
            FUN_1050_00f0(*(undefined2 *)(iVar6 + 2));
            *(undefined2 *)(iVar6 + 2) = 0;
            LOCALUNLOCK(0x1050,local_c);
            return;
          }
          iVar4 = FUN_1050_0162(0,0xffff,*(undefined2 *)(iVar6 + 2),iVar3);
          if (iVar4 == 0) {
            FUN_1050_0066(iVar3);
            goto LAB_1038_1ebc;
          }
        }
        LOCALUNLOCK(0x1050,local_c);
      }
      local_6 = local_6 + 1;
    } while (local_6 < local_8);
  }
  return;
}


