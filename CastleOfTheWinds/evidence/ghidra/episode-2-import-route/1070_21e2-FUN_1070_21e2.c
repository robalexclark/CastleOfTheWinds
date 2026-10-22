// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:21e2; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1068_070a, KERNEL::LOCALUNLOCK, FUN_1068_0000, FUN_1070_1afa, FUN_1070_01c6, FUN_1030_0298, FUN_1088_2290, FUN_1040_031a]
// Callers: [WNDPROC]

void __cdecl16far FUN_1070_21e2(void)

{
  int iVar1;
  char cVar2;
  uint uVar3;
  int iVar4;
  undefined2 uVar5;
  int iVar6;
  undefined2 uVar7;
  
  iVar1 = ((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3;
  uVar7 = 0x1088;
  cVar2 = FUN_1088_2290(*(undefined1 *)(iVar1 + 0xcf2));
  iVar6 = 0;
  if (*(char *)(iVar1 + 0xcf4) != '\0') {
    uVar7 = 0x32f0;
    iVar6 = LOCALLOCK(0x1088,((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar1 + 0xcf4)]);
  }
  if (cVar2 == '\x05') {
    if ((iVar6 != 0) && ((*(byte *)(iVar6 + 4) & 0x7f) != 0)) {
      iVar4 = (*(byte *)(iVar6 + 4) & 0x7f) * 9;
      FUN_1068_070a(0,0,*(undefined2 *)(iVar4 + 0x24da),*(undefined2 *)(iVar4 + 0x24dc),
                    *(undefined2 *)(iVar4 + 0x24d8),*(undefined2 *)(iVar4 + 0x24d6));
      if (*(char *)(iVar4 + 0x24de) != '\0') {
        FUN_1068_0000(*(undefined2 *)(iVar4 + 0x24da),*(undefined2 *)(iVar4 + 0x24dc),
                      -*(int *)(iVar4 + 0x24d8),*(undefined2 *)(iVar4 + 0x24d6),0x1e,
                      (undefined2 *)&DAT_10d8_4dec,(undefined2 *)&DAT_10d8_4f1e);
      }
      uVar7 = 0x1040;
      uVar3 = FUN_1040_031a(100);
      if (0x21 < uVar3) goto LAB_1070_23c2;
      *(byte *)(iVar6 + 4) = *(byte *)(iVar6 + 4) & 0x80;
      iVar4 = FUN_1070_1afa(iVar6);
      if (iVar4 == 0) goto LAB_1070_23c2;
      LOCALUNLOCK(0x1040,((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar1 + 0xcf4)]);
      FUN_1070_01c6(*(undefined1 *)(iVar1 + 0xcf4));
      *(byte *)(iVar1 + 0xcf3) = *(byte *)(iVar1 + 0xcf3) & 0xfe;
      *(undefined1 *)(iVar1 + 0xcf4) = 0;
LAB_1070_22f3:
      uVar7 = 0x32f0;
      iVar6 = 0;
      goto LAB_1070_23c2;
    }
    uVar5 = 0x39b;
  }
  else {
    if (cVar2 != '\t') goto LAB_1070_23c2;
    if ((iVar6 != 0) && ((*(byte *)(iVar6 + 4) & 0x7f) != 0)) {
      iVar4 = (*(byte *)(iVar6 + 4) & 0x7f) * 9;
      FUN_1068_070a(0,0,*(undefined2 *)(iVar4 + 0x23e7),*(undefined2 *)(iVar4 + 0x23e9),
                    *(undefined2 *)(iVar4 + 0x23e5),*(undefined2 *)(iVar4 + 0x23e3));
      if (*(char *)(iVar4 + 0x23eb) != '\0') {
        FUN_1068_0000(*(undefined2 *)(iVar4 + 0x23e7),*(undefined2 *)(iVar4 + 0x23e9),
                      -*(int *)(iVar4 + 0x23e5),*(undefined2 *)(iVar4 + 0x23e3),0x1e,
                      (undefined2 *)&DAT_10d8_4dec,(undefined2 *)&DAT_10d8_4f1e);
      }
      uVar7 = 0x1040;
      uVar3 = FUN_1040_031a(100);
      if (0x21 < uVar3) goto LAB_1070_23c2;
      *(byte *)(iVar6 + 4) = *(byte *)(iVar6 + 4) & 0x80;
      iVar4 = FUN_1070_1afa(iVar6);
      if (iVar4 == 0) goto LAB_1070_23c2;
      LOCALUNLOCK(0x1040,((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar1 + 0xcf4)]);
      FUN_1070_01c6(*(undefined1 *)(iVar1 + 0xcf4));
      *(undefined1 *)(iVar1 + 0xcf4) = 0;
      *(byte *)(iVar1 + 0xcf3) = *(byte *)(iVar1 + 0xcf3) & 0xfe;
      goto LAB_1070_22f3;
    }
    uVar5 = 0x13c;
  }
  uVar7 = 0x1030;
  FUN_1030_0298(0,uVar5);
LAB_1070_23c2:
  if (iVar6 != 0) {
    LOCALUNLOCK(uVar7,((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar1 + 0xcf4)]);
  }
  return;
}


