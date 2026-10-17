// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:20d8; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK]
// Callers: [FUN_1070_1fda, FUN_1058_18f6, FUN_1068_1afa, FUN_1068_18c4, FUN_1090_1140]

undefined2 __stdcall16far
FUN_1070_20d8(undefined2 param_1,undefined2 param_2,undefined1 param_3,undefined2 param_4)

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
  LOCALUNLOCK(0x2cf0,param_4,uVar2);
  return param_4;
}


