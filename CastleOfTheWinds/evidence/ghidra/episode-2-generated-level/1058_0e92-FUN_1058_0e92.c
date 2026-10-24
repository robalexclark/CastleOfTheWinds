// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:0e92; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far
FUN_1058_0e92(undefined2 param_1,undefined2 param_2,undefined1 param_3,undefined2 param_4)

{
  undefined1 *puVar1;
  undefined2 uVar2;
  
  uVar2 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  *puVar1 = 0x11;
  puVar1[1] = param_3;
  puVar1[9] = puVar1[9] | 1;
  *(undefined2 *)(puVar1 + 2) = 10;
  *(undefined2 *)(puVar1 + 4) = 0;
  LOCALUNLOCK(0x32f0,param_4,uVar2);
  return param_4;
}


