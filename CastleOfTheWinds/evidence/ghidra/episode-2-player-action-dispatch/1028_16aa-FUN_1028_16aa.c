// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:16aa; signature and types are provisional.
// Calls: [USER::UPDATEWINDOW, FUN_1088_135c, FUN_1088_2290, FUN_1040_031a, FUN_1030_0298, FUN_1040_10b6, FUN_1040_0bb6]
// Callers: [FUN_1020_081e, FUN_1020_04a4]

void __cdecl16far FUN_1028_16aa(void)

{
  bool bVar1;
  undefined2 uVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  uint uVar6;
  char *pcVar7;
  int iVar8;
  undefined2 uVar9;
  int local_14;
  char *local_e;
  int local_c;
  int local_a;
  
  bVar1 = false;
  uVar2 = FUN_1040_10b6(600,0);
  uVar9 = 0x1040;
  iVar3 = FUN_1040_0bb6(1,uVar2);
  if (iVar3 == 0) {
    FUN_1030_0298(0,0x27f);
    return;
  }
  if (DAT_10d8_4e22 == 0) {
    local_a = 0;
  }
  else {
    local_a = DAT_10d8_4e22 - 1;
    if ((uint)DAT_10d8_4e22 < DAT_10d8_0388 - 1U) {
      local_14 = 3;
      goto LAB_1028_170e;
    }
  }
  local_14 = 2;
LAB_1028_170e:
  if (DAT_10d8_4e23 == 0) {
    iVar3 = 0;
    local_c = 2;
  }
  else {
    iVar3 = DAT_10d8_4e23 - 1;
    if ((uint)DAT_10d8_4e23 < DAT_10d8_038a - 1U) {
      local_c = 3;
    }
    else {
      local_c = 2;
    }
  }
  uVar4 = (int)(DAT_10d8_4df3 / '\x02') + 0x28;
  if (local_14 != 0) {
    local_e = (char *)((local_a * 0x40 + iVar3) * 3 + 0xcf2);
    do {
      if (local_c != 0) {
        iVar8 = 0;
        pcVar7 = local_e;
        do {
          uVar9 = 0x1088;
          iVar5 = FUN_1088_2290(*pcVar7);
          if ((iVar5 == 0xb) && ((pcVar7[1] & 0x10U) != 0)) {
            uVar9 = 0x1040;
            uVar6 = FUN_1040_031a(100);
            if (uVar6 < uVar4) {
              pcVar7[1] = pcVar7[1] & 0xef;
              uVar2 = 0x23b;
LAB_1028_17ca:
              FUN_1030_0298(0,uVar2);
              uVar9 = 0x1088;
              FUN_1088_135c(0,iVar3 + iVar8,local_a);
              bVar1 = true;
            }
          }
          else if (*pcVar7 == '\x19') {
            uVar9 = 0x1040;
            uVar6 = FUN_1040_031a(100);
            if (uVar6 < uVar4) {
              *(uint *)pcVar7 = CONCAT11((char)((uint)*(undefined2 *)pcVar7 >> 8),0x10);
              uVar2 = 0x23c;
              goto LAB_1028_17ca;
            }
          }
          pcVar7 = pcVar7 + 3;
          iVar8 = iVar8 + 1;
        } while (iVar8 < local_c);
      }
      local_e = local_e + 0xc0;
      local_a = local_a + 1;
      local_14 = local_14 + -1;
    } while (local_14 != 0);
  }
  if (bVar1) {
    UPDATEWINDOW(uVar9,DAT_10d8_4fc6);
  }
  return;
}


