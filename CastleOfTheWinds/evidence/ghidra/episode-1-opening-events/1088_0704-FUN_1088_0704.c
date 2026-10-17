// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:0704; signature and types are provisional.
// Calls: [FUN_1088_090e, FUN_1060_5344, KERNEL::LOCALLOCK, USER::POSTMESSAGE, KERNEL::LOCALUNLOCK, FUN_1048_0298, FUN_1088_07ee, FUN_1040_113e]
// Callers: [FUN_1088_063a, FUN_1088_0618, FUN_1088_065c, FUN_1088_067e, FUN_1088_022e, FUN_1088_06c2, FUN_1088_06e2, FUN_1088_06a0]

void __stdcall16far FUN_1088_0704(int param_1,int param_2)

{
  byte bVar1;
  int iVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  
  bVar1 = *(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce4);
  if (DAT_10f8_0508 == 0) {
    uVar5 = ((undefined2 *)&DAT_10f8_4960)[bVar1];
    uVar4 = 0x2cf0;
    iVar2 = LOCALLOCK();
    if ((param_1 != 2) && (param_1 != 3)) {
      if (*(int *)(param_2 + 0xc) == 0) {
        uVar3 = FUN_1088_07ee(param_1);
        *(undefined2 *)(param_2 + 0xc) = uVar3;
      }
      else {
        FUN_1088_090e(param_1);
      }
    }
    if (*(int *)(param_2 + 10) == 0) {
      uVar4 = 0x1060;
      uVar3 = FUN_1060_5344(*(undefined2 *)(param_1 * 2 + 100));
      *(undefined2 *)(param_2 + 10) = uVar3;
    }
    DAT_10f8_05b0 = *(undefined2 *)(iVar2 + 2);
    *(undefined2 *)(iVar2 + 2) = *(undefined2 *)(param_2 + 0xc);
    LOCALUNLOCK(uVar4,((undefined2 *)&DAT_10f8_4960)[bVar1],uVar5);
    DAT_10f8_05ae = param_1;
    POSTMESSAGE(0x2cf0,0,0,0x68,0x111);
  }
  else {
    FUN_1048_0298(0,0x2b5);
    DAT_10f8_032c = FUN_1040_113e(DAT_10f8_4d1f,DAT_10f8_4d1e);
  }
  return;
}


