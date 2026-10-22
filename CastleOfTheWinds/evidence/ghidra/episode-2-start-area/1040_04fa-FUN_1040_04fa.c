// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:04fa; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1040_031a, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1038_07d4, FUN_1038_1da4, FUN_1080_1d9a, FUN_1038_0c6c, FUN_1038_1f24]

undefined2 __stdcall16far FUN_1040_04fa(uint param_1,uint *param_2,uint *param_3)

{
  int *piVar1;
  undefined2 *puVar2;
  undefined2 unaff_CS;
  char *local_e;
  uint local_c;
  int local_a;
  uint local_8;
  
  local_c = FUN_1040_031a(DAT_10d8_0388);
  local_8 = FUN_1040_031a(DAT_10d8_038a);
  local_e = (char *)((local_8 + local_c * 0x40) * 3 + 0xcf2);
  local_a = 0;
  if (0 < (int)(DAT_10d8_038a * DAT_10d8_0388)) {
    do {
      if (DAT_10d8_038a == local_8) {
        local_8 = 0;
        local_c = local_c + 1;
        if (local_c == DAT_10d8_0388) {
          local_c = 0;
        }
        local_e = (char *)(local_c * 0xc0 + 0xcf2);
      }
      if ((*local_e == '\x01') || (*local_e == '\x02')) {
        if ((param_1 != 0) && ((byte)local_e[2] != 0)) {
          puVar2 = (undefined2 *)&DAT_10d8_4a66 + (byte)local_e[2];
          piVar1 = (int *)LOCALLOCK(unaff_CS,*puVar2);
          if ((((param_1 & 1) != 0) && (*piVar1 != 0)) || (((param_1 & 2) != 0 && (piVar1[1] != 0)))
             ) {
            unaff_CS = 0x32f0;
            LOCALUNLOCK(0x32f0,*puVar2);
            goto LAB_1040_05ee;
          }
          unaff_CS = 0x32f0;
          LOCALUNLOCK(0x32f0,*puVar2);
        }
        if ((((param_1 & 4) == 0) || (DAT_10d8_4e22 != local_c)) || (DAT_10d8_4e23 != local_8)) {
          *param_3 = local_c;
          *param_2 = local_8;
          return 1;
        }
      }
LAB_1040_05ee:
      local_8 = local_8 + 1;
      local_e = local_e + 3;
      local_a = local_a + 1;
    } while (DAT_10d8_038a * DAT_10d8_0388 - local_a != 0 &&
             local_a <= (int)(DAT_10d8_038a * DAT_10d8_0388));
  }
  return 0;
}


