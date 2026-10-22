// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c0:0f06; signature and types are provisional.
// Calls: [USER::DESTROYWINDOW]
// Callers: [FUN_1000_1e7a]

void __cdecl16far FUN_10c0_0f06(void)

{
  int *piVar1;
  int iVar2;
  int iVar3;
  int *piVar4;
  undefined2 unaff_CS;
  undefined2 uVar5;
  int local_8;
  
  if ((DAT_10d8_4dc2 != 0) && (local_8 = DAT_10d8_4dc2 + -1, -1 < local_8)) {
    piVar4 = (int *)((int)(undefined2 *)&DAT_10d8_4c75 + local_8 * 0x11);
    do {
      uVar5 = unaff_CS;
      if ((*(byte *)(piVar4 + -2) & 1) == 0) {
        piVar1 = (int *)*piVar4;
        if (piVar1 != (int *)0x0) {
          iVar2 = *piVar1;
          iVar3 = *(int *)(iVar2 + 10);
          while (iVar3 != 0) {
            piVar1 = (int *)*(undefined2 *)(iVar2 + 10);
            iVar2 = *piVar1;
            iVar3 = *(int *)(iVar2 + 10);
          }
          if (piVar1 != DAT_10d8_4ef0) {
            uVar5 = 0x32f0;
            DESTROYWINDOW(unaff_CS,*(undefined2 *)((int)piVar4 + -0xf));
          }
        }
      }
      else {
        *piVar4 = 0;
      }
      piVar4 = (int *)((int)piVar4 + -0x11);
      local_8 = local_8 + -1;
      unaff_CS = uVar5;
    } while (-1 < local_8);
  }
  return;
}


