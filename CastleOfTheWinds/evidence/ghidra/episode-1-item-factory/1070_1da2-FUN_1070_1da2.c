// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:1da2; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

undefined2 __stdcall16far
FUN_1070_1da2(undefined2 param_1,undefined2 param_2,int param_3,undefined2 param_4)

{
  undefined1 *puVar1;
  undefined2 uVar2;
  undefined2 uVar3;
  
  uVar3 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  *puVar1 = 0x14;
  puVar1[1] = (char)param_3;
  puVar1[9] = puVar1[9] | 1;
  puVar1[8] = puVar1[8] | 0x10;
  *(undefined2 *)(puVar1 + 4) = 0;
  *(undefined2 *)(puVar1 + 2) = 0;
  if (param_3 == 1) {
    uVar2 = 2;
  }
  else {
    uVar2 = 5;
  }
  FUN_1068_0b7c(0,1,0,uVar2,0x91,4,param_4);
  LOCALUNLOCK(0x1068,param_4,uVar3);
  return param_4;
}


