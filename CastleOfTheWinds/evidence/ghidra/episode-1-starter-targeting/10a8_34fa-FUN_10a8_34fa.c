// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:34fa; signature and types are provisional.
// Calls: [FUN_1090_3108, FUN_10a8_13fe, USER::SETCURSOR, FUN_1058_062a, FUN_1098_12a6]
// Callers: [FUN_10a8_0332]

void __stdcall16far FUN_10a8_34fa(int param_1,int param_2)

{
  undefined1 *puVar1;
  uint uVar2;
  int iVar3;
  int unaff_BP;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  DAT_10f8_4eac = DAT_10f8_3d72;
  SETCURSOR();
  FUN_10a8_13fe(1,&param_1,&param_2);
  uVar2 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce4);
  if ((uVar2 != 0) && (*(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar2] != 0)) {
    puVar1 = (undefined1 *)
             *(undefined2 *)*(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar2];
    FUN_1090_3108(puVar1);
    iVar3 = FUN_1058_062a(5,&local_8,&local_6,puVar1[0x17],puVar1[0x16]);
    if (iVar3 != 0) {
      FUN_1098_12a6(1,puVar1[1],*puVar1,local_8,local_6);
    }
  }
  return;
}


