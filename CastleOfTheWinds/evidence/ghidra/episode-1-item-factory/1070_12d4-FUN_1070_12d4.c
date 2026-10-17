// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:12d4; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK]
// Callers: [FUN_1068_07c2]

undefined2 __stdcall16far
FUN_1070_12d4(undefined2 param_1,undefined2 param_2,undefined1 param_3,undefined2 param_4)

{
  undefined1 *puVar1;
  undefined2 uVar2;
  
  uVar2 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  *puVar1 = 0x13;
  puVar1[1] = param_3;
  puVar1[9] = puVar1[9] & 0xfe;
  puVar1[8] = puVar1[8] | 0x20;
  *(undefined2 *)(puVar1 + 4) = 0;
  *(undefined2 *)(puVar1 + 2) = 0;
  LOCALUNLOCK(0x2cf0,param_4,uVar2);
  return param_4;
}


