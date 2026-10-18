// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:1418; signature and types are provisional.
// Calls: [FUN_1058_1268, FUN_1058_1628, FUN_10a0_1326]
// Callers: [FUN_1090_0b9a, FUN_10a8_359c, FUN_1090_0874, FUN_1090_27de]

void __stdcall16far FUN_10a0_1418(uint param_1,uint param_2,int param_3)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  uint uVar4;

  uVar1 = (uint)*(byte *)(param_3 + 0x16);
  uVar4 = (uint)*(byte *)(param_3 + 0x17);
  uVar2 = FUN_1058_1628(0,uVar4,uVar1,param_3);
  if (((param_2 != uVar1) || (uVar4 != param_1)) || (((*(byte *)(param_3 + 0xb) & 1) != 0) != uVar2)
     ) {
    if ((*(byte *)(param_3 + 0xb) & 1) != 0) {
      iVar3 = FUN_1058_1268(param_1,param_2);
      if (iVar3 != 0) {
        FUN_10a0_1326((*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce3) & 2) == 0,param_1,param_2);
      }
    }
    if (uVar2 != 0) {
      iVar3 = FUN_1058_1268(uVar4,uVar1);
      if (iVar3 != 0) {
        FUN_10a0_1326(0,uVar4,uVar1);
      }
    }
  }
  return;
}
