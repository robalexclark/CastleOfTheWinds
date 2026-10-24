// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:0a50; signature and types are provisional.
// Calls: [FUN_1088_2290, FUN_1028_0804, FUN_1040_031a]
// Callers: [FUN_1038_24ce, FUN_1090_122c]

undefined2 __stdcall16far FUN_1040_0a50(uint param_1,uint *param_2,uint *param_3,int *param_4)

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
  uStack_4 = 0x10d8;
  local_e = param_4[3] - param_4[1];
LAB_1040_0a6b:
  do {
    iVar1 = FUN_1040_031a(local_e);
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
        local_6 = (local_a * 0x40 + iVar1) * 3 + 0xcf2;
        iVar3 = 0;
        do {
          iVar2 = FUN_1028_0804(local_6);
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
    iVar1 = FUN_1040_031a(local_8);
    *param_2 = (uint)local_4e[iVar1];
    if (param_1 != 0) {
      iVar1 = (*param_3 * 0x40 + *param_2) * 3;
      local_6 = (uint)*(byte *)(iVar1 + 0xcf4);
      if ((local_6 != 0) &&
         (((((param_1 & 1) != 0 && (*(int *)*(int *)((undefined2 *)&DAT_10d8_4a66)[local_6] != 0))
           || (((param_1 & 2) != 0 &&
               (((int *)*(int *)((undefined2 *)&DAT_10d8_4a66)[local_6])[1] != 0)))) ||
          (((param_1 & 8) != 0 &&
           (iVar1 = FUN_1088_2290(*(undefined1 *)(iVar1 + 0xcf2)), iVar1 == 0xb))))))
      goto LAB_1040_0a6b;
    }
    if (((param_1 & 4) == 0) ||
       (((uint)DAT_10d8_4e22 != *param_3 || ((uint)DAT_10d8_4e23 != *param_2)))) {
      return 1;
    }
  } while( true );
}


