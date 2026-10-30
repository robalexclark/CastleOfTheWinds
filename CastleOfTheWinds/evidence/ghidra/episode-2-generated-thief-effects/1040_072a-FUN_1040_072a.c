// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:072a; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1028_0804, KERNEL::LOCALLOCK, FUN_1088_2290, FUN_1040_031a]
// Callers: [FUN_1098_0ba6, FUN_1090_122c, FUN_1090_2006, FUN_1080_1bf0]

undefined2 __stdcall16far FUN_1040_072a(uint param_1,uint *param_2,uint *param_3)

{
  int iVar1;
  int *piVar2;
  undefined2 *puVar3;
  undefined2 uVar4;
  undefined1 *local_e;
  uint local_c;
  int local_a;
  uint local_8;
  
  local_c = FUN_1040_031a(DAT_10d8_0388);
  local_8 = FUN_1040_031a(DAT_10d8_038a);
  local_e = (undefined1 *)((local_8 + local_c * 0x40) * 3 + 0xcf2);
  local_a = 0;
  if (0 < (int)(DAT_10d8_038a * DAT_10d8_0388)) {
    do {
      if (local_8 == DAT_10d8_038a) {
        local_8 = 0;
        local_c = local_c + 1;
        if (local_c == DAT_10d8_0388) {
          local_c = 0;
        }
        local_e = (undefined1 *)(local_c * 0xc0 + 0xcf2);
      }
      iVar1 = FUN_1028_0804(local_e);
      if (iVar1 != 0) {
        if ((param_1 != 0) && ((byte)local_e[2] != 0)) {
          puVar3 = (undefined2 *)&DAT_10d8_4a66 + (byte)local_e[2];
          uVar4 = 0x32f0;
          piVar2 = (int *)LOCALLOCK(0x1028,*puVar3);
          if ((((param_1 & 1) != 0) && (*piVar2 != 0)) || (((param_1 & 2) != 0 && (piVar2[1] != 0)))
             ) {
LAB_1040_0804:
            LOCALUNLOCK(uVar4,*puVar3);
            goto LAB_1040_0838;
          }
          if ((param_1 & 8) != 0) {
            uVar4 = 0x1088;
            iVar1 = FUN_1088_2290(*local_e);
            if (iVar1 == 0xb) goto LAB_1040_0804;
          }
          LOCALUNLOCK(uVar4,*puVar3);
        }
        if ((((param_1 & 4) == 0) || (DAT_10d8_4e22 != local_c)) || (DAT_10d8_4e23 != local_8)) {
          *param_3 = local_c;
          *param_2 = local_8;
          return 1;
        }
      }
LAB_1040_0838:
      local_8 = local_8 + 1;
      local_e = local_e + 3;
      local_a = local_a + 1;
    } while (DAT_10d8_038a * DAT_10d8_0388 - local_a != 0 &&
             local_a <= (int)(DAT_10d8_038a * DAT_10d8_0388));
  }
  return 0;
}


