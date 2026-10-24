// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:10fa; signature and types are provisional.
// Calls: [FUN_1010_0b0a, FUN_1010_0bb8]
// Callers: [FUN_1028_0000]

undefined2 __stdcall16far FUN_1040_10fa(undefined2 param_1,undefined2 param_2)

{
  undefined4 uVar1;
  long lVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  
  uVar4 = 0;
  uVar3 = 100;
  uVar1 = FUN_1010_0b0a(DAT_10d8_4e1e,0,param_1,param_2);
  lVar2 = FUN_1010_0bb8(uVar1,uVar3,uVar4);
  uVar3 = (undefined2)lVar2;
  if (lVar2 == 0) {
    uVar3 = 1;
  }
  return uVar3;
}


