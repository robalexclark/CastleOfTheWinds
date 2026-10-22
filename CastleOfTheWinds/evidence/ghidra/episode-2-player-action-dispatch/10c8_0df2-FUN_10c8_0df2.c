// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:0df2; signature and types are provisional.
// Calls: [FUN_10c8_1aca, FUN_10c8_0a06, USER::SETWINDOWTEXT, USER::INVALIDATERECT, FUN_1050_1bee]
// Callers: [INVENTORYWNDPROC, FUN_1020_04a4]

void __cdecl16far FUN_10c8_0df2(void)

{
  uint uVar1;
  undefined2 uVar2;
  undefined2 *puVar3;
  int *piVar4;
  undefined2 unaff_CS;
  int local_a;
  
  puVar3 = (undefined2 *)&DAT_10d8_4c66;
  local_a = 0;
  if (0 < DAT_10d8_4dc2) {
    do {
      if ((*(byte *)((int)puVar3 + 0xb) & 1) != 0) {
        uVar1 = (uint)*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf4);
        piVar4 = (int *)0x0;
        if (uVar1 != 0) {
          piVar4 = (int *)*(undefined2 *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[uVar1] + 2);
        }
        *(undefined2 *)((int)puVar3 + 0xf) = piVar4;
        if ((piVar4 == (int *)0x0) || (*(int *)(*piVar4 + 0x24) == 0)) {
          *(undefined2 *)((int)puVar3 + 0xd) = 0xffff;
        }
        else {
          *(undefined2 *)((int)puVar3 + 0xd) = 0;
        }
        INVALIDATERECT(unaff_CS,1,0,0,*puVar3);
        if (DAT_10d8_04d2 == -1) {
          uVar2 = 0x852;
        }
        else {
          uVar2 = 0x858;
        }
        unaff_CS = 0x32f0;
        SETWINDOWTEXT(0x32f0,uVar2,0x10d8,*puVar3);
        if ((piVar4 != (int *)0x0) && (DAT_10d8_04d2 != -1)) {
          unaff_CS = 0x1050;
          FUN_1050_1bee(piVar4);
        }
      }
      FUN_10c8_0a06(1,*puVar3);
      FUN_10c8_1aca(local_a);
      puVar3 = (undefined2 *)((int)puVar3 + 0x11);
      local_a = local_a + 1;
    } while (local_a < DAT_10d8_4dc2);
  }
  return;
}


