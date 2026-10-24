// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:21aa; signature and types are provisional.
// Calls: [USER::LOADBITMAP]
// Callers: [FUN_1098_0ba6, FUN_1038_07d4]

undefined2 __cdecl16far FUN_1088_21aa(void)

{
  undefined2 uVar1;
  int *piVar2;
  int iVar3;
  int local_6;
  
  uVar1 = 0x1088;
  piVar2 = (int *)*(undefined2 *)(DAT_10d8_0096 * 2 + 0x21);
  if (piVar2 != (int *)0x0) {
    local_6 = 0;
    do {
      uVar1 = CONCAT11(0x10,(char)*piVar2);
      *(undefined1 *)(local_6 + 0x4186) = (char)*piVar2;
      if ((*piVar2 != 0) && (iVar3 = *piVar2 + -0x30, ((undefined2 *)&DAT_10d8_4ef4)[iVar3] == 0)) {
        uVar1 = LOADBITMAP(0x1088,*(undefined2 *)(iVar3 * 2 + 0x52e),0);
        ((undefined2 *)&DAT_10d8_4ef4)[iVar3] = uVar1;
      }
      piVar2 = (int *)((int)piVar2 + 3);
      local_6 = local_6 + 1;
    } while (local_6 < 0x1a);
  }
  return uVar1;
}


