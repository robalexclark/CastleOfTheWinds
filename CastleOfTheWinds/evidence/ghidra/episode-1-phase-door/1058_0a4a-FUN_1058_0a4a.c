// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:0a4a; signature and types are provisional.
// Calls: [FUN_1040_07e0, FUN_1058_0314, FUN_10a0_2210]
// Callers: [FUN_1050_224c, FUN_10a8_122c]

undefined2 __stdcall16far FUN_1058_0a4a(uint param_1,uint *param_2,uint *param_3,int *param_4)

{
  int iVar1;
  int iVar2;
  int unaff_BP;
  int iVar3;
  undefined2 unaff_SS;
  byte local_4e [64];
  int local_e;
  int local_c;
  uint local_a;
  int local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_e = param_4[3] - param_4[1];
LAB_1058_0a65:
  do {
    iVar1 = FUN_1058_0314(local_e);
    local_a = iVar1 + param_4[1];
    local_c = 0;
    if (local_e < 1) {
      return 0;
    }
    while( true ) {
      local_8 = 0;
      iVar1 = *param_4;
      iVar3 = local_8;
      if (iVar1 < param_4[2]) {
        local_6 = (local_a * 0x40 + iVar1) * 3 + 0xce2;
        iVar3 = 0;
        do {
          iVar2 = FUN_1040_07e0(local_6);
          if (iVar2 != 0) {
            local_4e[iVar3] = (byte)iVar1;
            iVar3 = iVar3 + 1;
          }
          local_6 = local_6 + 3;
          iVar1 = iVar1 + 1;
        } while (iVar1 < param_4[2]);
      }
      local_8 = iVar3;
      if (local_8 != 0) break;
      local_a = local_a + 1;
      if (param_4[3] == local_a) {
        local_a = param_4[1];
      }
      local_c = local_c + 1;
      if (local_e <= local_c) {
        return 0;
      }
    }
    *param_3 = local_a;
    iVar1 = FUN_1058_0314(local_8);
    *param_2 = (uint)local_4e[iVar1];
    if (param_1 != 0) {
      iVar1 = (*param_3 * 0x40 + *param_2) * 3;
      local_6 = (uint)*(byte *)(iVar1 + 0xce4);
      if ((local_6 != 0) &&
         (((((param_1 & 1) != 0 && (*(int *)*(int *)((undefined2 *)&DAT_10f8_4960)[local_6] != 0))
           || (((param_1 & 2) != 0 &&
               (((int *)*(int *)((undefined2 *)&DAT_10f8_4960)[local_6])[1] != 0)))) ||
          (((param_1 & 8) != 0 &&
           (iVar1 = FUN_10a0_2210(*(undefined1 *)(iVar1 + 0xce2)), iVar1 == 0xb))))))
      goto LAB_1058_0a65;
    }
    if (((param_1 & 4) == 0) ||
       (((uint)DAT_10f8_4d1c != *param_3 || ((uint)DAT_10f8_4d1d != *param_2)))) {
      return 1;
    }
  } while( true );
}


