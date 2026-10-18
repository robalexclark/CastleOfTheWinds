// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:04f4; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1058_0314, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1050_1b90, FUN_1050_1e02, FUN_1050_0494, FUN_1098_133a, FUN_1050_0a3a]

undefined2 __stdcall16far FUN_1058_04f4(uint param_1,uint *param_2,uint *param_3)

{
  int *piVar1;
  undefined2 *puVar2;
  undefined2 unaff_CS;
  char *local_e;
  uint local_c;
  int local_a;
  uint local_8;
  
  local_c = FUN_1058_0314(DAT_10f8_0480);
  local_8 = FUN_1058_0314(DAT_10f8_0482);
  local_e = (char *)((local_8 + local_c * 0x40) * 3 + 0xce2);
  local_a = 0;
  if (0 < (int)(DAT_10f8_0482 * DAT_10f8_0480)) {
    do {
      if (DAT_10f8_0482 == local_8) {
        local_8 = 0;
        local_c = local_c + 1;
        if (local_c == DAT_10f8_0480) {
          local_c = 0;
        }
        local_e = (char *)(local_c * 0xc0 + 0xce2);
      }
      if ((*local_e == '\x01') || (*local_e == '\x02')) {
        if ((param_1 != 0) && ((byte)local_e[2] != 0)) {
          puVar2 = (undefined2 *)&DAT_10f8_4960 + (byte)local_e[2];
          piVar1 = (int *)LOCALLOCK(unaff_CS,*puVar2);
          if ((((param_1 & 1) != 0) && (*piVar1 != 0)) || (((param_1 & 2) != 0 && (piVar1[1] != 0)))
             ) {
            unaff_CS = 0x2cf0;
            LOCALUNLOCK(0x2cf0,*puVar2);
            goto LAB_1058_05e8;
          }
          unaff_CS = 0x2cf0;
          LOCALUNLOCK(0x2cf0,*puVar2);
        }
        if ((((param_1 & 4) == 0) || (DAT_10f8_4d1c != local_c)) || (DAT_10f8_4d1d != local_8)) {
          *param_3 = local_c;
          *param_2 = local_8;
          return 1;
        }
      }
LAB_1058_05e8:
      local_8 = local_8 + 1;
      local_e = local_e + 3;
      local_a = local_a + 1;
    } while (DAT_10f8_0482 * DAT_10f8_0480 - local_a != 0 &&
             local_a <= (int)(DAT_10f8_0482 * DAT_10f8_0480));
  }
  return 0;
}


