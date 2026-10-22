// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:20aa; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK]
// Callers: [FUN_1040_18f4, FUN_1050_1b10, FUN_1078_2206, FUN_1058_1fac, FUN_1050_18da]

undefined2 __stdcall16far
FUN_1058_20aa(undefined2 param_1,undefined2 param_2,undefined1 param_3,undefined2 param_4)

{
  undefined1 *puVar1;
  undefined2 uVar2;
  
  uVar2 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  *puVar1 = 0x12;
  puVar1[1] = param_3;
  puVar1[9] = puVar1[9] | 1;
  puVar1[9] = puVar1[9] | 8;
  *(undefined2 *)(puVar1 + 4) = 0;
  *(undefined2 *)(puVar1 + 2) = 0;
  *(undefined2 *)(puVar1 + 0x12) = param_1;
  *(undefined2 *)(puVar1 + 0x14) = param_2;
  LOCALUNLOCK(0x32f0,param_4,uVar2);
  return param_4;
}


