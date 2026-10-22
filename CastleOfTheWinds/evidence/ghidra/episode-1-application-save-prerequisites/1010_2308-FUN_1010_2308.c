// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:2308; signature and types are provisional.
// Calls: [FUN_1010_117d, KERNEL::DOS3CALL, FUN_1010_25d3]
// Callers: [FUN_1010_1394]

uint __cdecl16far FUN_1010_2308(undefined2 param_1,uint param_2,char param_3,uint param_4)

{
  code *pcVar1;
  uint uVar2;
  int iVar3;
  uint uVar4;
  byte bVar5;
  uint uVar6;
  uint extraout_DX;
  uint extraout_DX_00;
  uint uVar7;
  int unaff_BP;
  uint unaff_SS;
  uint uVar8;
  undefined1 uVar9;
  byte bVar10;
  char cVar11;
  undefined2 uVar12;
  
  cVar11 = param_3;
  uVar12 = 0x10f8;
  uVar8 = 0x10f8;
  _param_3 = param_4;
  uVar4 = 0;
  if (((param_2 & 0x8000) == 0) && (((param_2 & 0x4000) != 0 || ((DAT_10f8_0a1b & 0x80) == 0)))) {
    uVar4 = 0x80;
  }
  uVar9 = 0;
  uVar6 = param_2;
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    uVar2 = (*pcVar1)(cVar11,0x10f8,unaff_BP + 1);
  }
  else {
    uVar2 = DOS3CALL(0x1010);
  }
  if ((bool)uVar9) {
    if ((uVar2 != 2) || ((uVar6 & 0x100) == 0)) goto LAB_1010_237b;
    uVar4 = uVar4 & 0xff;
    FUN_1010_25d3();
    _param_3 = param_4;
    if ((cVar11 != '\0') || (uVar6 = param_4, (param_2 & 2) == 0)) {
      uVar6 = 0;
    }
LAB_1010_24dd:
    uVar9 = 0;
    if ((DAT_1010_0010 & 1) == 0) {
      pcVar1 = (code *)swi(0x21);
      uVar2 = (*pcVar1)();
    }
    else {
      uVar2 = DOS3CALL(0x1010);
    }
    if ((bool)uVar9) {
LAB_1010_24f6:
      uVar4 = FUN_1010_117d();
      return uVar4;
    }
    if ((cVar11 != '\0') || ((param_2 & 2) == 0)) {
      if ((DAT_1010_0010 & 1) == 0) {
        pcVar1 = (code *)swi(0x21);
        (*pcVar1)();
      }
      else {
        DOS3CALL(0x1010);
      }
      uVar9 = 0;
      if ((DAT_1010_0010 & 1) == 0) {
        pcVar1 = (code *)swi(0x21);
        uVar2 = (*pcVar1)();
      }
      else {
        uVar2 = DOS3CALL(0x1010);
      }
      if ((bool)uVar9) goto LAB_1010_24f6;
      if (((uVar4 & 0x100) == 0) && ((_param_3 & 1) != 0)) {
        uVar6 = (uint)(byte)((byte)uVar6 | 1);
        uVar9 = 0;
        if ((DAT_1010_0010 & 1) == 0) {
          pcVar1 = (code *)swi(0x21);
          (*pcVar1)();
        }
        else {
          DOS3CALL();
        }
        if ((bool)uVar9) goto LAB_1010_24f6;
      }
    }
  }
  else {
    if ((uVar6 & 0x500) == 0x500) {
      if ((DAT_1010_0010 & 1) == 0) {
        pcVar1 = (code *)swi(0x21);
        (*pcVar1)();
      }
      else {
        DOS3CALL(0x1010);
      }
      goto LAB_1010_237b;
    }
    uVar4 = CONCAT11(1,(char)uVar4);
    if ((DAT_1010_0010 & 1) == 0) {
      pcVar1 = (code *)swi(0x21);
      (*pcVar1)();
      uVar7 = extraout_DX_00;
    }
    else {
      DOS3CALL(0x1010);
      uVar7 = extraout_DX;
    }
    if ((uVar7 & 0x80) != 0) {
      uVar4 = uVar4 | 0x40;
    }
    if ((uVar4 & 0x40) == 0) {
      if ((param_2 & 0x200) == 0) {
        if (((uVar4 & 0x80) != 0) && ((param_2 & 2) != 0)) {
          if ((DAT_1010_0010 & 1) == 0) {
            pcVar1 = (code *)swi(0x21);
            (*pcVar1)();
          }
          else {
            uVar12 = 0x1010;
            DOS3CALL();
          }
          cVar11 = '\x10';
          if ((DAT_1010_0010 & 1) == 0) {
            pcVar1 = (code *)swi(0x21);
            iVar3 = (*pcVar1)(uVar12);
            uVar8 = unaff_SS;
          }
          else {
            uVar8 = 0x1010;
            iVar3 = DOS3CALL();
          }
          uVar4 = uVar8;
          if ((iVar3 != 0) && (cVar11 == '\x1a')) {
            if ((DAT_1010_0010 & 1) == 0) {
              pcVar1 = (code *)swi(0x21);
              (*pcVar1)();
            }
            else {
              uVar4 = 0x1010;
              DOS3CALL();
            }
            if ((DAT_1010_0010 & 1) == 0) {
              pcVar1 = (code *)swi(0x21);
              (*pcVar1)();
            }
            else {
              DOS3CALL(0x1010);
            }
          }
          uVar6 = 0;
          if ((DAT_1010_0010 & 1) == 0) {
            pcVar1 = (code *)swi(0x21);
            (*pcVar1)();
          }
          else {
            DOS3CALL(0x1010);
          }
        }
      }
      else {
        if ((param_2 & 3) == 0) {
          if ((DAT_1010_0010 & 1) == 0) {
            pcVar1 = (code *)swi(0x21);
            (*pcVar1)();
          }
          else {
            DOS3CALL(0x1010);
          }
          if ((DAT_1010_0010 & 1) == 0) {
            pcVar1 = (code *)swi(0x21);
            (*pcVar1)();
          }
          else {
            DOS3CALL(0x1010);
          }
          goto LAB_1010_24dd;
        }
        uVar6 = 0;
        if ((DAT_1010_0010 & 1) == 0) {
          pcVar1 = (code *)swi(0x21);
          (*pcVar1)();
        }
        else {
          DOS3CALL();
        }
      }
    }
  }
  bVar10 = (byte)uVar4;
  if ((uVar4 & 0x40) == 0) {
    if ((DAT_1010_0010 & 1) == 0) {
      pcVar1 = (code *)swi(0x21);
      (*pcVar1)();
    }
    else {
      DOS3CALL(0x1010);
    }
    bVar5 = 0;
    if ((uVar6 & 1) != 0) {
      bVar5 = 0x10;
    }
    if ((param_2 & 8) != 0) {
      bVar5 = bVar5 | 0x20;
    }
  }
  else {
    bVar5 = 0;
  }
  if (uVar2 < *(uint *)&DAT_10f8_08a6) {
    *(byte *)(uVar2 + 0x8ac) = bVar5 | bVar10 | 1;
    return uVar2;
  }
  if ((DAT_1010_0010 & 1) == 0) {
    pcVar1 = (code *)swi(0x21);
    (*pcVar1)();
  }
  else {
    DOS3CALL(0x1010);
  }
LAB_1010_237b:
  uVar4 = FUN_1010_117d();
  return uVar4;
}


