// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:2f12; signature and types are provisional.
// Calls: [FUN_10a0_21a8, USER::INVALIDATERECT, FUN_10a0_2210]
// Callers: [FUN_10a8_2e56, FUN_10a8_0e20, FUN_1050_26a6]

void __stdcall16far FUN_10a8_2f12(uint param_1,uint param_2,uint param_3,uint param_4,uint param_5)

{
  int iVar1;
  undefined2 uVar2;
  char *pcVar3;
  undefined2 unaff_CS;
  int local_e;
  char *local_a;
  int local_8;
  
  if (param_5 < param_3) {
    local_a = (char *)((param_5 * 0x40 + param_4) * 3 + 0xce2);
    local_e = param_3 - param_5;
    do {
      if (param_4 < param_2) {
        local_8 = param_2 - param_4;
        pcVar3 = local_a;
        do {
          pcVar3[1] = pcVar3[1] | 2;
          if ((param_1 & 1) != 0) {
            unaff_CS = 0x10a0;
            iVar1 = FUN_10a0_2210(*pcVar3);
            if (iVar1 == 0xb) {
              pcVar3[1] = pcVar3[1] & 0xef;
            }
          }
          if (((param_1 & 2) != 0) && (*pcVar3 == '\x19')) {
            *(uint *)pcVar3 = CONCAT11((char)((uint)*(undefined2 *)pcVar3 >> 8),0x10);
          }
          if (((param_1 & 4) != 0) && ((pcVar3[1] & 8U) != 0)) {
            if (*pcVar3 == '\x01') {
              uVar2 = CONCAT11((char)((uint)*(undefined2 *)pcVar3 >> 8),2);
LAB_10a8_2fc8:
              *(undefined2 *)pcVar3 = uVar2;
            }
            else {
              unaff_CS = 0x10a0;
              iVar1 = FUN_10a0_21a8(*pcVar3);
              if (iVar1 == 2) {
                uVar2 = CONCAT11(pcVar3[1],*pcVar3 + '\x1b');
                goto LAB_10a8_2fc8;
              }
            }
            pcVar3[1] = pcVar3[1] | 4;
          }
          pcVar3 = pcVar3 + 3;
          local_8 = local_8 + -1;
        } while (local_8 != 0);
      }
      local_a = local_a + 0xc0;
      local_e = local_e + -1;
    } while (local_e != 0);
  }
  INVALIDATERECT(unaff_CS,0,0,0,DAT_10f8_4eae);
  return;
}


