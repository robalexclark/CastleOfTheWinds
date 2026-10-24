// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1db8; signature and types are provisional.
// Calls: [FUN_1070_01c6, FUN_1078_5004, FUN_1070_1afa, FUN_1040_11ac, FUN_1078_50d6]
// Callers: [FUN_1038_0bf6]

int * __stdcall16far FUN_1040_1db8(int param_1,int param_2,int param_3)

{
  int *piVar1;
  int iVar2;
  int unaff_BP;
  int iVar3;
  int local_c;
  int local_a;
  uint local_8;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar3 = 1;
  do {
    FUN_1040_11ac(iVar3,DAT_10d8_4e23,DAT_10d8_4e22,&local_c,&local_a);
    local_8 = (uint)*(byte *)((local_a * 0x40 + local_c) * 3 + 0xcf4);
    if (local_8 != 0) {
      local_6 = (undefined2 *)((undefined2 *)&DAT_10d8_4a66)[local_8];
      piVar1 = (int *)*(int *)*local_6;
      if ((((piVar1 != (int *)0x0) && ((*(byte *)(*piVar1 + 0xb) & 2) == 0)) &&
          (iVar2 = FUN_1078_5004(piVar1), iVar2 == 0)) &&
         ((param_3 == 0 && param_2 == 0 ||
          (iVar2 = FUN_1078_50d6(param_2,param_3,*piVar1), iVar2 != 0)))) {
        if (param_1 == 0) {
          return piVar1;
        }
        *(undefined2 *)*local_6 = 0;
        iVar3 = FUN_1070_1afa(*local_6);
        if (iVar3 == 0) {
          return piVar1;
        }
        FUN_1070_01c6(local_8);
        *(undefined1 *)((local_a * 0x40 + local_c) * 3 + 0xcf4) = 0;
        return piVar1;
      }
    }
    iVar3 = iVar3 + 1;
    if (8 < iVar3) {
      return (int *)0x0;
    }
  } while( true );
}


