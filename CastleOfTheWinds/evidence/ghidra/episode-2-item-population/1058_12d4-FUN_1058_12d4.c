// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:12d4; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_0b7a, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far
FUN_1058_12d4(undefined2 param_1,undefined2 param_2,undefined1 param_3,undefined2 param_4)

{
  undefined1 *puVar1;
  int iVar2;
  undefined2 uVar3;
  
  uVar3 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  *puVar1 = 0x13;
  puVar1[1] = param_3;
  puVar1[9] = puVar1[9] & 0xfe;
  puVar1[8] = puVar1[8] | 0x20;
  *(undefined2 *)(puVar1 + 4) = 0;
  *(undefined2 *)(puVar1 + 2) = 0;
  LOCALUNLOCK(0x32f0,param_4,uVar3);
  iVar2 = FUN_1050_0b7a(4,0,0,0,0,0,param_4);
  if ((iVar2 == 0) || (iVar2 = FUN_1050_0b7a(0,0x6d,0,0xd,0x7c,4,param_4), iVar2 == 0)) {
    param_4 = 0;
  }
  return param_4;
}


