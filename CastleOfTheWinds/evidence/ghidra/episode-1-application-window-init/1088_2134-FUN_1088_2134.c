// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:2134; signature and types are provisional.
// Calls: [FUN_1080_070a, FUN_1048_0298, FUN_10a0_2210, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_1088_0196, FUN_1088_1a2a, FUN_1080_0000, KERNEL::LOCALUNLOCK]
// Callers: [WNDPROC]

void __cdecl16far FUN_1088_2134(void)

{
  int iVar1;
  char cVar2;
  uint uVar3;
  int iVar4;
  undefined2 uVar5;
  int iVar6;
  undefined2 uVar7;
  
  iVar1 = ((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3;
  uVar7 = 0x10a0;
  cVar2 = FUN_10a0_2210(*(undefined1 *)(iVar1 + 0xce2));
  iVar6 = 0;
  if (*(char *)(iVar1 + 0xce4) != '\0') {
    uVar7 = 0x2cf0;
    iVar6 = LOCALLOCK(0x10a0,((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar1 + 0xce4)]);
  }
  if (cVar2 == '\x05') {
    if ((iVar6 != 0) && ((*(byte *)(iVar6 + 4) & 0x7f) != 0)) {
      iVar4 = (*(byte *)(iVar6 + 4) & 0x7f) * 9;
      FUN_1080_070a(0,0,*(undefined2 *)(iVar4 + 0x242c),*(undefined2 *)(iVar4 + 0x242e),
                    *(undefined2 *)(iVar4 + 0x242a),*(undefined2 *)(iVar4 + 0x2428));
      if (*(char *)(iVar4 + 0x2430) != '\0') {
        FUN_1080_0000(*(undefined2 *)(iVar4 + 0x242c),*(undefined2 *)(iVar4 + 0x242e),
                      -*(int *)(iVar4 + 0x242a),*(undefined2 *)(iVar4 + 0x2428),0x1e,
                      (undefined2 *)&DAT_10f8_4ce6,(undefined2 *)&DAT_10f8_4e1e);
      }
      uVar7 = 0x1058;
      uVar3 = FUN_1058_0314(100);
      if (0x21 < uVar3) goto LAB_1088_2314;
      *(byte *)(iVar6 + 4) = *(byte *)(iVar6 + 4) & 0x80;
      iVar4 = FUN_1088_1a2a(iVar6);
      if (iVar4 == 0) goto LAB_1088_2314;
      LOCALUNLOCK(0x1058,((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar1 + 0xce4)]);
      FUN_1088_0196(*(undefined1 *)(iVar1 + 0xce4));
      *(byte *)(iVar1 + 0xce3) = *(byte *)(iVar1 + 0xce3) & 0xfe;
      *(undefined1 *)(iVar1 + 0xce4) = 0;
LAB_1088_2245:
      uVar7 = 0x2cf0;
      iVar6 = 0;
      goto LAB_1088_2314;
    }
    uVar5 = 0x39b;
  }
  else {
    if (cVar2 != '\t') goto LAB_1088_2314;
    if ((iVar6 != 0) && ((*(byte *)(iVar6 + 4) & 0x7f) != 0)) {
      iVar4 = (*(byte *)(iVar6 + 4) & 0x7f) * 9;
      FUN_1080_070a(0,0,*(undefined2 *)(iVar4 + 0x2339),*(undefined2 *)(iVar4 + 0x233b),
                    *(undefined2 *)(iVar4 + 0x2337),*(undefined2 *)(iVar4 + 0x2335));
      if (*(char *)(iVar4 + 0x233d) != '\0') {
        FUN_1080_0000(*(undefined2 *)(iVar4 + 0x2339),*(undefined2 *)(iVar4 + 0x233b),
                      -*(int *)(iVar4 + 0x2337),*(undefined2 *)(iVar4 + 0x2335),0x1e,
                      (undefined2 *)&DAT_10f8_4ce6,(undefined2 *)&DAT_10f8_4e1e);
      }
      uVar7 = 0x1058;
      uVar3 = FUN_1058_0314(100);
      if (0x21 < uVar3) goto LAB_1088_2314;
      *(byte *)(iVar6 + 4) = *(byte *)(iVar6 + 4) & 0x80;
      iVar4 = FUN_1088_1a2a(iVar6);
      if (iVar4 == 0) goto LAB_1088_2314;
      LOCALUNLOCK(0x1058,((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar1 + 0xce4)]);
      FUN_1088_0196(*(undefined1 *)(iVar1 + 0xce4));
      *(undefined1 *)(iVar1 + 0xce4) = 0;
      *(byte *)(iVar1 + 0xce3) = *(byte *)(iVar1 + 0xce3) & 0xfe;
      goto LAB_1088_2245;
    }
    uVar5 = 0x13c;
  }
  uVar7 = 0x1048;
  FUN_1048_0298(0,uVar5);
LAB_1088_2314:
  if (iVar6 != 0) {
    LOCALUNLOCK(uVar7,((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar1 + 0xce4)]);
  }
  return;
}


