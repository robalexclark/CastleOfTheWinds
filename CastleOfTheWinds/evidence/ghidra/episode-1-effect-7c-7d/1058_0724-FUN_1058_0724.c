// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:0724; signature and types are provisional.
// Calls: [FUN_1058_0314, KERNEL::LOCALLOCK, FUN_10a0_2210, FUN_1040_07e0, KERNEL::LOCALUNLOCK]
// Callers: [FUN_10a8_2006, FUN_10a8_122c, FUN_1098_1190, FUN_10b0_0ba6]

undefined2 __stdcall16far FUN_1058_0724(uint param_1,uint *param_2,uint *param_3)

{
  int iVar1;
  int *piVar2;
  undefined2 *puVar3;
  undefined2 uVar4;
  undefined1 *local_e;
  uint local_c;
  int local_a;
  uint local_8;
  
  local_c = FUN_1058_0314(DAT_10f8_0480);
  local_8 = FUN_1058_0314(DAT_10f8_0482);
  local_e = (undefined1 *)((local_8 + local_c * 0x40) * 3 + 0xce2);
  local_a = 0;
  if (0 < (int)(DAT_10f8_0482 * DAT_10f8_0480)) {
    do {
      if (local_8 == DAT_10f8_0482) {
        local_8 = 0;
        local_c = local_c + 1;
        if (local_c == DAT_10f8_0480) {
          local_c = 0;
        }
        local_e = (undefined1 *)(local_c * 0xc0 + 0xce2);
      }
      iVar1 = FUN_1040_07e0(local_e);
      if (iVar1 != 0) {
        if ((param_1 != 0) && ((byte)local_e[2] != 0)) {
          puVar3 = (undefined2 *)&DAT_10f8_4960 + (byte)local_e[2];
          uVar4 = 0x2cf0;
          piVar2 = (int *)LOCALLOCK(0x1040,*puVar3);
          if ((((param_1 & 1) != 0) && (*piVar2 != 0)) || (((param_1 & 2) != 0 && (piVar2[1] != 0)))
             ) {
LAB_1058_07fe:
            LOCALUNLOCK(uVar4,*puVar3);
            goto LAB_1058_0832;
          }
          if ((param_1 & 8) != 0) {
            uVar4 = 0x10a0;
            iVar1 = FUN_10a0_2210(*local_e);
            if (iVar1 == 0xb) goto LAB_1058_07fe;
          }
          LOCALUNLOCK(uVar4,*puVar3);
        }
        if ((((param_1 & 4) == 0) || (DAT_10f8_4d1c != local_c)) || (DAT_10f8_4d1d != local_8)) {
          *param_3 = local_c;
          *param_2 = local_8;
          return 1;
        }
      }
LAB_1058_0832:
      local_8 = local_8 + 1;
      local_e = local_e + 3;
      local_a = local_a + 1;
    } while (DAT_10f8_0482 * DAT_10f8_0480 - local_a != 0 &&
             local_a <= (int)(DAT_10f8_0482 * DAT_10f8_0480));
  }
  return 0;
}


