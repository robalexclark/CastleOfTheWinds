// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:34b8; signature and types are provisional.
// Calls: [USER::SETCURSOR, FUN_1090_13fe, FUN_1078_55dc, FUN_1040_0630, FUN_1080_1d06]
// Callers: [FUN_1090_0332]

void __stdcall16far FUN_1090_34b8(int param_1,int param_2)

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
  uStack_4 = 0x10d8;
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  SETCURSOR();
  FUN_1090_13fe(1,&param_1,&param_2);
  uVar2 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf4);
  if ((uVar2 != 0) && (*(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar2] != 0)) {
    puVar1 = (undefined1 *)
             *(undefined2 *)*(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar2];
    FUN_1078_55dc(puVar1);
    iVar3 = FUN_1040_0630(5,&local_8,&local_6,puVar1[0x17],puVar1[0x16]);
    if (iVar3 != 0) {
      FUN_1080_1d06(1,puVar1[1],*puVar1,local_8,local_6);
    }
  }
  return;
}


