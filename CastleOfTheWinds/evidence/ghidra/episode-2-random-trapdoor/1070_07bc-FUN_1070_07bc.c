// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:07bc; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1028_1162, FUN_1030_0298, FUN_1048_55b2, KERNEL::LOCALUNLOCK, USER::POSTMESSAGE, FUN_1070_08a6, FUN_1070_0a1a]
// Callers: [FUN_1070_0648, FUN_1070_068a, FUN_1070_06f0, FUN_1070_0712, FUN_1070_06ce, FUN_1070_0734, FUN_1070_025e, FUN_1070_06ac, FUN_1070_0668, FUN_1070_0756, FUN_1070_0778, FUN_1070_079a]

void __stdcall16far FUN_1070_07bc(int param_1,int param_2)

{
  byte bVar1;
  int iVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  
  bVar1 = *(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf4);
  if (DAT_10d8_0410 == 0) {
    uVar5 = ((undefined2 *)&DAT_10d8_4a66)[bVar1];
    uVar4 = 0x32f0;
    iVar2 = LOCALLOCK();
    if ((param_1 != 5) && (param_1 != 0xb)) {
      if (*(int *)(param_2 + 0xc) == 0) {
        uVar3 = FUN_1070_08a6(param_1);
        *(undefined2 *)(param_2 + 0xc) = uVar3;
      }
      else {
        FUN_1070_0a1a(param_1);
      }
    }
    if (*(int *)(param_2 + 10) == 0) {
      uVar4 = 0x1048;
      uVar3 = FUN_1048_55b2(*(undefined2 *)(param_1 * 2 + 0x70));
      *(undefined2 *)(param_2 + 10) = uVar3;
    }
    DAT_10d8_04d4 = *(undefined2 *)(iVar2 + 2);
    *(undefined2 *)(iVar2 + 2) = *(undefined2 *)(param_2 + 0xc);
    LOCALUNLOCK(uVar4,((undefined2 *)&DAT_10d8_4a66)[bVar1],uVar5);
    DAT_10d8_04d2 = param_1;
    POSTMESSAGE(0x32f0,0,0,0x68,0x111);
  }
  else {
    FUN_1030_0298(0,0x2b5);
    DAT_10d8_023a = FUN_1028_1162(DAT_10d8_4e25,DAT_10d8_4e24);
  }
  return;
}


