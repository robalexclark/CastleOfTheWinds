// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1dba; signature and types are provisional.
// Calls: [FUN_1088_0196, FUN_1090_2b3a, FUN_1058_11ae, FUN_1088_1a2a, FUN_1090_2c0c]
// Callers: [FUN_1050_09c4]

int * __stdcall16far FUN_1058_1dba(int param_1,int param_2,int param_3)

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
  uStack_4 = 0x10f8;
  iVar3 = 1;
  do {
    FUN_1058_11ae(iVar3,DAT_10f8_4d1d,DAT_10f8_4d1c,&local_c,&local_a);
    local_8 = (uint)*(byte *)((local_a * 0x40 + local_c) * 3 + 0xce4);
    if (local_8 != 0) {
      local_6 = (undefined2 *)((undefined2 *)&DAT_10f8_4960)[local_8];
      piVar1 = (int *)*(int *)*local_6;
      if ((((piVar1 != (int *)0x0) && ((*(byte *)(*piVar1 + 0xb) & 2) == 0)) &&
          (iVar2 = FUN_1090_2b3a(piVar1), iVar2 == 0)) &&
         ((param_3 == 0 && param_2 == 0 ||
          (iVar2 = FUN_1090_2c0c(param_2,param_3,*piVar1), iVar2 != 0)))) {
        if (param_1 == 0) {
          return piVar1;
        }
        *(undefined2 *)*local_6 = 0;
        iVar3 = FUN_1088_1a2a(*local_6);
        if (iVar3 == 0) {
          return piVar1;
        }
        FUN_1088_0196(local_8);
        *(undefined1 *)((local_a * 0x40 + local_c) * 3 + 0xce4) = 0;
        return piVar1;
      }
    }
    iVar3 = iVar3 + 1;
    if (8 < iVar3) {
      return (int *)0x0;
    }
  } while( true );
}


