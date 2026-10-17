// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:0d12; signature and types are provisional.
// Calls: [FUN_1058_02d2, USER::SHOWCURSOR, FUN_1088_0196, USER::RELEASECAPTURE, FUN_1040_113e, USER::SETCURSOR, FUN_1088_1a2a, FUN_1058_1320, FUN_1058_0bb0, FUN_10a0_1326, FUN_1058_10b8, FUN_1058_0314, FUN_1048_0298]
// Callers: [FUN_1038_04a4]

void __stdcall16far FUN_1040_0d12(uint param_1,uint param_2)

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
  DAT_10f8_0098 = 0;
  if ((DAT_10f8_4d1c == param_2) && (DAT_10f8_4d1d == param_1)) {
    uVar3 = 0x1d3;
  }
  else {
    iVar4 = FUN_1058_02d2(param_1,param_2);
    if (iVar4 == 0) {
      uVar3 = 0x1d1;
    }
    else {
      iVar4 = (param_2 * 0x40 + param_1) * 3;
      pcVar7 = (char *)(iVar4 + 0xce2);
      if (((*pcVar7 == '\"') || (*pcVar7 == '=')) || (*pcVar7 == -0x5f)) {
        uVar8 = FUN_1058_10b8(600,0);
        iVar5 = FUN_1058_0bb0(1,uVar8);
        if (iVar5 == 0) {
          uVar3 = 0x27f;
        }
        else {
          iVar5 = *(int *)((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar4 + 0xce4)];
          uVar6 = FUN_1058_0314(100);
          if (uVar6 < (uint)*(byte *)((*(byte *)(iVar5 + 4) & 0x7f) + 0x33c) +
                      (int)(DAT_10f8_4cef / '\x02') + DAT_10f8_4d04) {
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
              uVar8 = CONCAT11(*(undefined1 *)(iVar4 + 0xce3),uVar2);
            }
            *(undefined2 *)pcVar7 = uVar8;
            *(byte *)(iVar4 + 0xce3) = *(byte *)(iVar4 + 0xce3) & 0xfe;
            *(byte *)(iVar5 + 4) = *(byte *)(iVar5 + 4) & 0x80;
            iVar5 = FUN_1088_1a2a(iVar5);
            if (iVar5 != 0) {
              FUN_1088_0196(*(undefined1 *)(iVar4 + 0xce4));
              *(undefined1 *)(iVar4 + 0xce4) = 0;
            }
            FUN_10a0_1326(1,param_1,param_2);
            FUN_1048_0298(0,0x252);
            iVar4 = (int)(100 - (uint)*(byte *)((bVar1 & 0x7f) + 0x33c)) / 0x19;
            uVar8 = 0x1058;
            FUN_1058_1320(iVar4,iVar4 >> 0xf);
            goto LAB_1040_0e84;
          }
          if (uVar6 < 0x5f) {
            uVar3 = 0x253;
          }
          else {
            DAT_10f8_032c = FUN_1040_113e(param_1,param_2);
            uVar3 = 0x254;
          }
        }
      }
      else {
        uVar3 = 0x251;
      }
    }
  }
  uVar8 = 0x1048;
  FUN_1048_0298(0,uVar3);
LAB_1040_0e84:
  DAT_10f8_4eac = DAT_10f8_3d72;
  SETCURSOR(uVar8,DAT_10f8_3d72);
  DAT_10f8_032a = 0;
  if (DAT_10f8_4136 == 0) {
    SHOWCURSOR(0x2cf0,0);
  }
  return;
}


