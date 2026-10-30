// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0d36; signature and types are provisional.
// Calls: [FUN_1070_01c6, FUN_1040_131e, FUN_1088_135c, FUN_1070_1afa, FUN_1040_02d8, USER::SETCURSOR, FUN_1040_0bb6, FUN_1040_031a, USER::SHOWCURSOR, FUN_1040_10b6, USER::RELEASECAPTURE, FUN_1028_1162, FUN_1030_0298]
// Callers: [FUN_1020_04a4]

void __stdcall16far FUN_1028_0d36(uint param_1,uint param_2)

{
  byte bVar1;
  undefined1 uVar2;
  undefined2 uVar3;
  int iVar4;
  int iVar5;
  uint uVar6;
  char *pcVar7;
  undefined2 uVar8;
  
  RELEASECAPTURE();
  DAT_10d8_0098 = 0;
  if ((DAT_10d8_4e22 == param_2) && (DAT_10d8_4e23 == param_1)) {
    uVar3 = 0x1d3;
  }
  else {
    iVar4 = FUN_1040_02d8(param_1,param_2);
    if (iVar4 == 0) {
      uVar3 = 0x1d1;
    }
    else {
      iVar4 = (param_2 * 0x40 + param_1) * 3;
      pcVar7 = (char *)(iVar4 + 0xcf2);
      if (((*pcVar7 == '\"') || (*pcVar7 == '=')) || (*pcVar7 == -0x5f)) {
        uVar8 = FUN_1040_10b6(600,0);
        iVar5 = FUN_1040_0bb6(1,uVar8);
        if (iVar5 == 0) {
          uVar3 = 0x27f;
        }
        else {
          iVar5 = *(int *)((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar4 + 0xcf4)];
          uVar6 = FUN_1040_031a(100);
          if (uVar6 < (uint)*(byte *)((*(byte *)(iVar5 + 4) & 0x7f) + 0x24a) +
                      (int)(DAT_10d8_4df5 / '\x02') + DAT_10d8_4e0a) {
            bVar1 = *(byte *)(iVar5 + 4);
            if (*pcVar7 == '\"') {
              uVar8 = CONCAT11((char)((uint)*(undefined2 *)pcVar7 >> 8),1);
            }
            else {
              if (*pcVar7 == '=') {
                uVar2 = 2;
              }
              else {
                uVar2 = 3;
              }
              uVar8 = CONCAT11(*(undefined1 *)(iVar4 + 0xcf3),uVar2);
            }
            *(undefined2 *)pcVar7 = uVar8;
            *(byte *)(iVar4 + 0xcf3) = *(byte *)(iVar4 + 0xcf3) & 0xfe;
            *(byte *)(iVar5 + 4) = *(byte *)(iVar5 + 4) & 0x80;
            iVar5 = FUN_1070_1afa(iVar5);
            if (iVar5 != 0) {
              FUN_1070_01c6(*(undefined1 *)(iVar4 + 0xcf4));
              *(undefined1 *)(iVar4 + 0xcf4) = 0;
            }
            FUN_1088_135c(1,param_1,param_2);
            FUN_1030_0298(0,0x252);
            iVar4 = (int)(100 - (uint)*(byte *)((bVar1 & 0x7f) + 0x24a)) / 0x19;
            uVar8 = 0x1040;
            FUN_1040_131e(iVar4,iVar4 >> 0xf);
            goto LAB_1028_0ea8;
          }
          if (uVar6 < 0x5f) {
            uVar3 = 0x253;
          }
          else {
            DAT_10d8_023a = FUN_1028_1162(param_1,param_2);
            uVar3 = 0x254;
          }
        }
      }
      else {
        uVar3 = 0x251;
      }
    }
  }
  uVar8 = 0x1030;
  FUN_1030_0298(0,uVar3);
LAB_1028_0ea8:
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  SETCURSOR(uVar8,DAT_10d8_3d82);
  DAT_10d8_0238 = 0;
  if (DAT_10d8_423c == 0) {
    SHOWCURSOR(0x32f0,0);
  }
  return;
}


